using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using DataTable.Blazor;
using DemoBlazor;

namespace DemoServer;

public sealed record QueryResult(IReadOnlyList<Order> Rows, int Total);

/// <summary>
/// Searches, filters, sorts and pages the orders, by the same rules as the component does in the browser
/// (packages/table/src/model). A change to one side belongs in the other, with a parity test.
/// </summary>
public sealed class OrderQuery
{
    private const char Separator = '\0';
    private const int Empty = -1;
    private static readonly CompareInfo English = CultureInfo.GetCultureInfo("en").CompareInfo;

    private readonly Order[] orders;
    private readonly string[] texts;
    private readonly ConcurrentDictionary<string, int[]> ranks = new();

    public OrderQuery(IEnumerable<Order> all)
    {
        orders = [.. all];
        texts = [.. orders.Select(order => string.Join(Separator, Texts(order)).ToLowerInvariant())];
    }

    public QueryResult Run(TableQuery query)
    {
        if (query.Search is null || query.Filters is null || query.Sort is null)
        {
            throw new InvalidQueryException("search, filters and sort are required.");
        }
        if (query.Page < 1) throw new InvalidQueryException("page starts at 1.");
        var size = PageSize(query.PageSize);

        var tests = query.Filters.Select(Test).ToArray();
        var needle = Normalize(query.Search);
        var order = Sorted(query.Sort);
        var matching = order
            .Where(index => tests.All(test => test(orders[index])))
            .Where(index => needle.Length == 0 || texts[index].Contains(needle, StringComparison.Ordinal))
            .ToArray();

        var start = size is null ? 0 : (long)(query.Page - 1) * size.Value;
        var rows = matching.Skip((int)Math.Min(start, matching.Length)).Take(size ?? matching.Length);
        return new QueryResult([.. rows.Select(index => orders[index])], matching.Length);
    }

    /// <summary>The number of rows per page; null for all.</summary>
    private static int? PageSize(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String when value.GetString() == "all" => null,
        JsonValueKind.Number when value.TryGetInt32(out var size) && size is 10 or 25 or 50 or 100 => size,
        _ => throw new InvalidQueryException("pageSize is 10, 25, 50, 100 or \"all\"."),
    };

    private static string Normalize(string text) => text.Replace("\0", "").Trim().ToLowerInvariant();

    private static IEnumerable<string> Texts(Order order) =>
    [
        order.Id,
        order.Customer,
        order.Country,
        .. order.Shipments.SelectMany(shipment => (string[])
        [
            shipment.Id,
            shipment.Carrier,
            .. shipment.Items.SelectMany(item => (string[])[item.Id, item.Product]),
        ]),
    ];

    private static Column ColumnNamed(string? field) =>
        OrderTable.Columns.FirstOrDefault(column => column.Field == field)
        ?? throw new InvalidQueryException($"There is no column '{field}'.");

    private static object? Value(Order order, string field) => field switch
    {
        "id" => order.Id,
        "customer" => order.Customer,
        "country" => order.Country,
        "status" => order.Status,
        "ordered" => order.Ordered,
        "delivered" => order.Delivered,
        "total" => (double)order.Total,
        _ => throw new InvalidQueryException($"There is no column '{field}'."),
    };

    /// <summary>A test of one order for one filter. A row without a value never passes.</summary>
    private static Func<Order, bool> Test(QueryFilter? filter)
    {
        var column = ColumnNamed(filter?.Field);
        var field = column.Field;
        InvalidQueryException Invalid() => new($"Invalid filter for '{field}'.");

        switch (filter!.Type)
        {
            case "text" when column.Type == ColumnType.Text && filter.Text is not null:
                var needle = Normalize(filter.Text);
                return order => Value(order, field) is string text
                    && text.ToLowerInvariant().Contains(needle, StringComparison.Ordinal);

            case "choices" when column.Type == ColumnType.Status && filter.Values is not null:
                var choices = column.Choices!.Select(choice => choice.Value).ToHashSet();
                if (!filter.Values.All(value => value is not null && choices.Contains(value))) throw Invalid();
                var values = filter.Values.ToHashSet();
                return values.Count == 0 ? _ => true : order => values.Contains(Value(order, field) as string);

            case "range" when column.Type == ColumnType.Number:
                double? Number(JsonElement end) => end.ValueKind switch
                {
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    JsonValueKind.Number => end.GetDouble(),
                    _ => throw Invalid(),
                };
                var (low, high) = (Number(filter.From), Number(filter.To));
                return order => Value(order, field) is double number
                    && !(number < low) && !(number > high);

            case "range" when column.Type == ColumnType.Date:
                DateOnly? Date(JsonElement end)
                {
                    if (end.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
                    // Not by the culture of the server, which may count the years differently.
                    return end.ValueKind == JsonValueKind.String
                        && DateOnly.TryParseExact(
                            end.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                            ? date
                            : throw Invalid();
                }
                var (first, last) = (Date(filter.From), Date(filter.To));
                return order => Value(order, field) is DateOnly day && !(day < first) && !(day > last);

            default:
                throw Invalid();
        }
    }

    /// <summary>The indices of the orders sorted by each column in turn; ties keep the order of the file.</summary>
    private int[] Sorted(IReadOnlyList<QuerySort?> sort)
    {
        var keys = sort.Select(entry =>
        {
            var column = ColumnNamed(entry?.Field);
            var sign = entry!.Direction switch
            {
                "ascending" => 1,
                "descending" => -1,
                _ => throw new InvalidQueryException("direction is 'ascending' or 'descending'."),
            };
            return (Ranks: ranks.GetOrAdd(column.Field, _ => Ranks(column)), Sign: sign);
        }).ToArray();

        var order = Enumerable.Range(0, orders.Length).ToArray();
        if (keys.Length == 0) return order;
        Array.Sort(order, (a, b) =>
        {
            foreach (var (rank, sign) in keys)
            {
                var (x, y) = (rank[a], rank[b]);
                if (x == y) continue;
                // Empty values come last in both directions.
                if (x == Empty || y == Empty) return x == Empty ? 1 : -1;
                return (x - y) * sign;
            }
            return a - b;
        });
        return order;
    }

    /// <summary>The place of each order's value among the values of a column.</summary>
    private int[] Ranks(Column column)
    {
        object? Key(Order order)
        {
            var value = Value(order, column.Field);
            if (value is null or "") return null;
            // A status sorts by the order of the choices.
            return column.Type == ColumnType.Status
                ? column.Choices!.TakeWhile(choice => choice.Value != (string)value).Count()
                : value;
        }

        var keys = orders.Select(Key).ToArray();
        var comparer = Comparer<object>.Create((a, b) =>
            a is string text ? English.Compare(text, (string)b, CompareOptions.None) : Comparer<object>.Default.Compare(a, b));
        var distinct = keys.OfType<object>().Distinct().ToArray();
        Array.Sort(distinct, comparer);

        var places = new Dictionary<object, int>();
        var place = 0;
        for (var i = 0; i < distinct.Length; i++)
        {
            if (i > 0 && comparer.Compare(distinct[i - 1], distinct[i]) != 0) place++;
            places[distinct[i]] = place;
        }
        return [.. keys.Select(key => key is null ? Empty : places[key])];
    }
}
