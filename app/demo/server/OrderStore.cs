using System.Collections.Concurrent;
using System.Text.Json;

namespace DataTable.Demo;

/// <summary>
/// The orders in memory, and search, filtering, sorting and paging over them. It gives the same
/// rows in the same order as the component does with rows in the browser (query.ts).
/// </summary>
public sealed class OrderStore
{
    private readonly Order[] _orders;
    private readonly Lazy<string[]> _searchable;
    // Built when first used and then kept. Requests run at the same time.
    private readonly ConcurrentDictionary<OrderColumn, string[]> _lowered = new();
    private readonly ConcurrentDictionary<OrderColumn, IComparable?[]> _keys = new();

    public OrderStore(Order[] orders)
    {
        _orders = orders;
        _searchable = new(() => [.. _orders.Select(Searchable)]);
    }

    public static OrderStore Load(string path)
    {
        using var file = File.OpenRead(path);
        return new(JsonSerializer.Deserialize<Order[]>(file, JsonSerializerOptions.Web)!);
    }

    public OrderPage Query(OrderQuery query)
    {
        IEnumerable<int> found = Enumerable.Range(0, _orders.Length);
        if (query.Search.Length > 0)
        {
            var wanted = TextRule.Lower(query.Search);
            var searchable = _searchable.Value;
            found = found.Where(i => searchable[i].Contains(wanted, StringComparison.Ordinal));
        }
        foreach (var filter in query.Filters) found = Filtered(found, filter);

        var positions = found.ToArray();
        if (query.Sort.Count > 0) Sort(positions, query.Sort);

        var size = query.PageSize ?? positions.Length;
        var skip = (int)Math.Min((long)(query.Page - 1) * size, positions.Length);
        return new([.. positions.Skip(skip).Take(size).Select(i => _orders[i])], positions.Length);
    }

    /// <summary>The values that search looks in: the text of the order and of all below it.</summary>
    private static string Searchable(Order order)
    {
        var values = new List<string> { order.Id, order.Customer, order.Country };
        foreach (var shipment in order.Shipments)
        {
            values.Add(shipment.Id);
            values.Add(shipment.Carrier);
            foreach (var item in shipment.Items)
            {
                values.Add(item.Id);
                values.Add(item.Product);
            }
        }
        // The separator cannot be typed, so no search runs from one value into the next.
        return TextRule.Lower(string.Join('\0', values));
    }

    private IEnumerable<int> Filtered(IEnumerable<int> found, OrderFilter filter)
    {
        var column = filter.Column;
        switch (column.Type)
        {
            case ColumnType.Text when !string.IsNullOrEmpty(filter.Text):
                var lowered = _lowered.GetOrAdd(column, c => [.. _orders.Select(o => TextRule.Lower(c.Text!(o) ?? ""))]);
                var wanted = TextRule.Lower(filter.Text);
                return found.Where(i => lowered[i].Contains(wanted, StringComparison.Ordinal));
            case ColumnType.Status when filter.Values is { Count: > 0 } values:
                return found.Where(i => values.Contains(column.Text!(_orders[i])!));
            case ColumnType.Number when filter.From is not null || filter.To is not null:
                return found.Where(i => column.Number!(_orders[i]) is var n && !(n < filter.From) && !(n > filter.To));
            case ColumnType.Date when filter.FromDate is not null || filter.ToDate is not null:
                return found.Where(i => column.Text!(_orders[i]) is { } date
                    && (filter.FromDate is null || string.CompareOrdinal(date, filter.FromDate) >= 0)
                    && (filter.ToDate is null || string.CompareOrdinal(date, filter.ToDate) <= 0));
            default:
                return found;
        }
    }

    private IComparable? Key(OrderColumn column, Order order)
    {
        if (column.Type == ColumnType.Number) return column.Number!(order);
        var text = column.Text!(order);
        if (string.IsNullOrEmpty(text)) return null;
        return column.Type switch
        {
            ColumnType.Status => Array.IndexOf(OrderColumns.Statuses, text) is var place and >= 0 ? place : OrderColumns.Statuses.Length,
            ColumnType.Date => text,
            _ => TextRule.SortKey(text),
        };
    }

    /// <summary>Sorts by several columns. Missing values come last in either direction.</summary>
    private void Sort(int[] positions, IReadOnlyList<OrderSort> sort)
    {
        var keys = sort.Select(s => (Keys: _keys.GetOrAdd(s.Column, c => [.. _orders.Select(o => Key(c, o))]), s.Descending)).ToArray();
        Array.Sort(positions, (a, b) =>
        {
            foreach (var (values, descending) in keys)
            {
                var x = values[a];
                var y = values[b];
                if (x is null || y is null)
                {
                    if (x is null && y is null) continue;
                    return x is null ? 1 : -1;
                }
                var order = x is string text ? string.CompareOrdinal(text, (string)y) : x.CompareTo(y);
                if (order != 0) return descending ? -Math.Sign(order) : order;
            }
            // Equal rows keep their original order.
            return a.CompareTo(b);
        });
    }
}
