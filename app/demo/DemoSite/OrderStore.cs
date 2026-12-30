using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using System.Text.Json;
using DataTable.Blazor;
using DemoBlazor;

namespace DemoSite;

/// <summary>
/// Search, filters, sorting and paging on the server, by the same rules as the web component has
/// for rows in the browser (packages/data-table/src/query.ts). Change both together.
/// </summary>
public sealed class OrderStore
{
    /// <summary>What a value sorts by.</summary>
    private readonly record struct SortKey(double Number, string Text, string Lower) : IComparable<SortKey>
    {
        public int CompareTo(SortKey other)
        {
            var result = Number.CompareTo(other.Number);
            if (result == 0) result = string.CompareOrdinal(Text, other.Text);
            return result != 0 ? result : string.CompareOrdinal(Lower, other.Lower);
        }

        public static SortKey Of(double number) => new(number, "", "");
        public static SortKey? Of(DateOnly? date) => date is { } value ? Of(value.DayNumber) : null;
        public static SortKey? Of(string? text) =>
            string.IsNullOrEmpty(text) ? null : new(0, Fold(text), text.ToLowerInvariant());
    }

    private static readonly Dictionary<string, Func<Order, string?>> Texts = new()
    {
        ["id"] = order => order.Id,
        ["customer"] = order => order.Customer,
        ["country"] = order => order.Country,
    };

    private static readonly Dictionary<string, int> StatusOrder = OrderTable.Columns
        .Single(column => column.Field == "status")
        .Options!.Select((option, index) => (option.Value, index))
        .ToDictionary(pair => pair.Value, pair => pair.index);

    private static readonly Dictionary<string, Func<Order, SortKey?>> SortKeys = new()
    {
        ["id"] = order => SortKey.Of(order.Id),
        ["customer"] = order => SortKey.Of(order.Customer),
        ["country"] = order => SortKey.Of(order.Country),
        ["status"] = order => SortKey.Of(StatusOrder.GetValueOrDefault(order.Status, StatusOrder.Count)),
        ["ordered"] = order => SortKey.Of(order.Ordered),
        ["delivered"] = order => SortKey.Of(order.Delivered),
        ["total"] = order => SortKey.Of(order.Total),
    };

    private readonly Order[] orders;
    private readonly Dictionary<string, string[]> lower;
    private readonly ConcurrentDictionary<DataTableSort, int[]> sorted = new();

    public OrderStore(IWebHostEnvironment environment)
    {
        using var stream = environment.WebRootFileProvider.GetFileInfo("data/orders.json").CreateReadStream();
        orders = JsonSerializer.Deserialize<Order[]>(stream, JsonSerializerOptions.Web)!;
        lower = Texts.ToDictionary(
            text => text.Key,
            text => orders.Select(order => text.Value(order)?.ToLowerInvariant() ?? "").ToArray());
    }

    /// <summary>The requested page, or <c>null</c> when the query does not fit the orders.</summary>
    public DataTableResult<Order>? Find(DataTableQuery query)
    {
        if (query is not { Search: not null, Filters: not null, Page: >= 1, PageSize: >= 0 }) return null;
        if (query.Sort is { } sort && (sort.Field is null || !SortKeys.ContainsKey(sort.Field))) return null;

        var tests = new List<Func<int, bool>>();
        if (query.Search != "")
        {
            var wanted = query.Search.ToLowerInvariant();
            tests.Add(index => lower.Values.Any(texts => texts[index].Contains(wanted, StringComparison.Ordinal)));
        }
        foreach (var (field, filter) in query.Filters)
        {
            if (TestFor(field, filter) is not { } test) return null;
            tests.Add(test);
        }

        var order = query.Sort is null ? Enumerable.Range(0, orders.Length) : sorted.GetOrAdd(query.Sort, Sort);
        var matches = order.Where(index => tests.TrueForAll(test => test(index))).ToList();

        var size = query.PageSize == DataTableQuery.AllRows ? matches.Count : query.PageSize;
        var skip = (int)Math.Min((long)(query.Page - 1) * size, matches.Count);
        var rows = matches.Skip(skip).Take(size).Select(index => orders[index]).ToList();
        return new DataTableResult<Order>(rows, matches.Count);
    }

    private Func<int, bool>? TestFor(string field, DataTableFilter filter)
    {
        switch (filter)
        {
            case DataTableTextFilter { Value: not null } text when lower.TryGetValue(field, out var texts):
                var wanted = text.Value.ToLowerInvariant();
                return index => texts[index].Contains(wanted, StringComparison.Ordinal);

            case DataTableStatusFilter { Values: not null } status when field == "status":
                var chosen = status.Values.ToHashSet();
                return index => chosen.Count == 0 || chosen.Contains(orders[index].Status);

            case DataTableNumberFilter number when field == "total":
                return index => (number.From is null || orders[index].Total >= number.From)
                             && (number.To is null || orders[index].Total <= number.To);

            case DataTableDateFilter date when field is "ordered" or "delivered":
                Func<Order, DateOnly?> value = field == "ordered" ? order => order.Ordered : order => order.Delivered;
                return index => value(orders[index]) is var day
                             && ((date.From is null && date.To is null)
                                 || (day is not null && (date.From is null || day >= date.From) && (date.To is null || day <= date.To)));

            default:
                return null;
        }
    }

    /// <summary>
    /// The indexes of all orders in sorted order. Orders without a value come last and equal
    /// ones keep their original order, ascending as well as descending.
    /// </summary>
    private int[] Sort(DataTableSort sort)
    {
        var keys = orders.Select(SortKeys[sort.Field]).ToArray();
        var sign = sort.Direction == DataTableSortDirection.Ascending ? 1 : -1;
        var order = Enumerable.Range(0, orders.Length).ToArray();
        Array.Sort(order, (a, b) =>
        {
            var result = (keys[a], keys[b]) switch
            {
                (null, null) => 0,
                (null, _) => 1,
                (_, null) => -1,
                ({ } first, { } second) => first.CompareTo(second) * sign,
            };
            return result != 0 ? result : a.CompareTo(b);
        });
        return order;
    }

    /// <summary>English alphabetical order without depending on the ICU version: Å with A, Ö and Ø with O.</summary>
    private static string Fold(string text)
    {
        var result = new StringBuilder(text.Length);
        foreach (var character in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) is UnicodeCategory.NonSpacingMark
                or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark) continue;
            _ = character switch
            {
                'ø' => result.Append('o'),
                'æ' => result.Append("ae"),
                'œ' => result.Append("oe"),
                'ß' => result.Append("ss"),
                'đ' or 'ð' => result.Append('d'),
                'ł' => result.Append('l'),
                _ => result.Append(character),
            };
        }
        return result.ToString();
    }
}
