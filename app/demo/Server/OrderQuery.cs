using System.Globalization;
using DataTable.Blazor;
using Demo.Client;

namespace Demo.Server;

/// <summary>
/// Search, filters, sorting and paging of the orders on the server. The rules are those of
/// <c>packages/data-table/src/engine.ts</c>, and <c>tests/e2e/parity.spec.ts</c> compares the two.
/// </summary>
public static class OrderQuery
{
    private static readonly string[] Statuses = ["New", "Packed", "Shipped", "Delivered", "Returned"];

    /// <summary>The root collation, as <c>Intl.Collator('en')</c> in the browser.</summary>
    private static readonly Comparer<string?> Alphabet = Comparer<string?>.Create(
        (a, b) => CultureInfo.InvariantCulture.CompareInfo.Compare(a, b, CompareOptions.None));

    private static readonly Dictionary<string, Func<Order, string>> TextColumns = new()
    {
        ["id"] = order => order.Id,
        ["customer"] = order => order.Customer,
        ["country"] = order => order.Country,
    };

    private static readonly Dictionary<string, Func<Order, DateOnly?>> DateColumns = new()
    {
        ["ordered"] = order => order.Ordered,
        ["delivered"] = order => order.Delivered,
    };

    public static DataTablePage<Order> Run(IReadOnlyList<Order> orders, DataTableQuery query)
    {
        if (query.PageSize <= 0) throw new ArgumentException("The page size has to be at least 1.");

        IEnumerable<Order> matching = orders;
        if (query.Search.Length > 0)
        {
            matching = matching.Where(order => TextColumns.Values.Any(text => Contains(text(order), query.Search)));
        }

        foreach (var filter in query.Filters) matching = matching.Where(Matches(filter));
        if (query.Sort is { } sort) matching = Sorted(matching, sort);

        var rows = matching.ToList();
        if (query.PageSize is not { } size) return new(rows, rows.Count);

        var lastPage = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)size));
        var page = Math.Clamp(query.Page, 1, lastPage);
        return new(rows.Skip((page - 1) * size).Take(size).ToList(), rows.Count);
    }

    private static bool Contains(string value, string text) =>
        value.ToLowerInvariant().Contains(text.ToLowerInvariant(), StringComparison.Ordinal);

    private static Func<Order, bool> Matches(DataTableFilter filter)
    {
        switch (filter)
        {
            case DataTableTextFilter text when TextColumns.TryGetValue(text.Field, out var value):
                return order => Contains(value(order), text.Text);

            case DataTableChoicesFilter { Field: "status" } choices:
                return order => choices.Values.Contains(order.Status);

            case DataTableNumberFilter { Field: "total" } range:
                return order => (range.From is null || (double)order.Total >= range.From)
                    && (range.To is null || (double)order.Total <= range.To);

            case DataTableDateFilter range when DateColumns.TryGetValue(range.Field, out var date):
                // A comparison with a missing date is false, so such a row is left out.
                return order => date(order) is { } day
                    && (range.From is null || day >= range.From)
                    && (range.To is null || day <= range.To);

            default:
                throw new ArgumentException($"There is no such filter for '{filter.Field}'.");
        }
    }

    private static IEnumerable<Order> Sorted(IEnumerable<Order> orders, DataTableSort sort)
    {
        var direction = sort.Direction;
        if (TextColumns.TryGetValue(sort.Field, out var text))
        {
            return By(orders, order => text(order) is { Length: > 0 } value ? value : null, Alphabet, direction);
        }

        if (DateColumns.TryGetValue(sort.Field, out var date))
        {
            return By(orders, date, Comparer<DateOnly?>.Default, direction);
        }

        return sort.Field switch
        {
            "status" => By(orders, StatusRank, Comparer<int?>.Default, direction),
            "total" => By(orders, order => (decimal?)order.Total, Comparer<decimal?>.Default, direction),
            _ => throw new ArgumentException($"There is no column '{sort.Field}'."),
        };
    }

    private static int? StatusRank(Order order)
    {
        if (order.Status.Length == 0) return null;
        var rank = Array.IndexOf(Statuses, order.Status);
        return rank < 0 ? Statuses.Length : rank;
    }

    /// <summary>
    /// Rows without a value come last in both directions. LINQ sorts are stable,
    /// so rows with the same value keep their order.
    /// </summary>
    private static IOrderedEnumerable<Order> By<TKey>(
        IEnumerable<Order> orders, Func<Order, TKey> key, IComparer<TKey> comparer, DataTableSortDirection direction)
    {
        var emptyLast = orders.OrderBy(order => key(order) is null);
        return direction == DataTableSortDirection.Ascending
            ? emptyLast.ThenBy(key, comparer)
            : emptyLast.ThenByDescending(key, comparer);
    }
}
