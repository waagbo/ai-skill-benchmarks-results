using DataTable.Blazor;
using DemoBlazor;

namespace DemoSite;

/// <summary>
/// Search, filters, sorting and paging on the server, by the same rules as in the browser:
/// text is compared without regard to case and sorted by the Unicode collation, equal rows
/// keep their original order, and rows without a value come last and match no filter.
/// </summary>
public static class OrderQuery
{
    private static readonly Dictionary<string, Func<Order, string>> Texts = new()
    {
        ["id"] = order => order.Id,
        ["customer"] = order => order.Customer,
        ["country"] = order => order.Country,
    };

    private static readonly Dictionary<string, Func<Order, string>> Statuses = new()
    {
        ["status"] = order => order.Status,
    };

    private static readonly Dictionary<string, Func<Order, DateOnly?>> Dates = new()
    {
        ["ordered"] = order => order.Ordered,
        ["delivered"] = order => order.Delivered,
    };

    private static readonly Dictionary<string, Func<Order, decimal?>> Numbers = new()
    {
        ["total"] = order => order.Total,
    };

    public static bool IsValid(DataTableQuery query) =>
        query is { Search: not null, Filters: not null, Page: >= 1, PageSize: null or >= 1 }
        && query.Filters.All(IsKnown)
        && (query.Sort is null || IsKnown(query.Sort.Field));

    private static bool IsKnown(string field) =>
        Texts.ContainsKey(field) || Statuses.ContainsKey(field) || Dates.ContainsKey(field) || Numbers.ContainsKey(field);

    private static bool IsKnown(DataTableFilter filter) => filter switch
    {
        DataTableTextFilter text => text.Value is not null && Texts.ContainsKey(text.Field),
        DataTableChoicesFilter choices => choices.Values is not null && Statuses.ContainsKey(choices.Field),
        DataTableDateFilter date => Dates.ContainsKey(date.Field),
        DataTableNumberFilter number => Numbers.ContainsKey(number.Field),
        _ => false,
    };

    public static DataTableResult<Order> Run(IReadOnlyList<Order> orders, DataTableQuery query)
    {
        IEnumerable<Order> matching = orders;

        if (query.Search.Length > 0)
        {
            var needle = query.Search.ToLowerInvariant();
            matching = matching.Where(order => Texts.Values.Any(text => Contains(text(order), needle)));
        }

        foreach (var filter in query.Filters) matching = matching.Where(Matches(filter));

        var result = Sorted(matching, query.Sort).ToList();
        if (query.PageSize is not { } size) return new(result, result.Count);

        var skip = (int)Math.Min(result.Count, (long)(query.Page - 1) * size);
        return new(result.Skip(skip).Take(size).ToList(), result.Count);
    }

    private static bool Contains(string value, string lowerCaseNeedle) =>
        value.Length > 0 && value.ToLowerInvariant().Contains(lowerCaseNeedle, StringComparison.Ordinal);

    private static Func<Order, bool> Matches(DataTableFilter filter)
    {
        switch (filter)
        {
            case DataTableTextFilter text:
                var value = Texts[text.Field];
                var needle = text.Value.ToLowerInvariant();
                return order => Contains(value(order), needle);

            case DataTableChoicesFilter choices:
                var status = Statuses[choices.Field];
                var wanted = choices.Values.ToHashSet(StringComparer.Ordinal);
                return order => wanted.Contains(status(order));

            case DataTableDateFilter date:
                var day = Dates[date.Field];
                return order => day(order) is { } d
                    && (date.From is null || d >= date.From)
                    && (date.To is null || d <= date.To);

            case DataTableNumberFilter number:
                var amount = Numbers[number.Field];
                return order => amount(order) is { } n
                    && (number.From is null || (double)n >= number.From)
                    && (number.To is null || (double)n <= number.To);

            default:
                throw new ArgumentException($"Unknown filter {filter.GetType().Name}.", nameof(filter));
        }
    }

    private static IEnumerable<Order> Sorted(IEnumerable<Order> orders, DataTableSort? sort)
    {
        if (sort is null) return orders;
        var descending = sort.Direction == DataTableSortDirection.Descending;

        if (Dates.TryGetValue(sort.Field, out var date)) return By(orders, date, Comparer<DateOnly?>.Default, descending);
        if (Numbers.TryGetValue(sort.Field, out var number)) return By(orders, number, Comparer<decimal?>.Default, descending);
        var text = Texts.TryGetValue(sort.Field, out var found) ? found : Statuses[sort.Field];
        return By(orders, text, StringComparer.InvariantCulture, descending);
    }

    // OrderBy is stable, which keeps equal rows in their original order.
    private static IOrderedEnumerable<Order> By<TKey>(
        IEnumerable<Order> orders, Func<Order, TKey> key, IComparer<TKey> comparer, bool descending)
    {
        var emptyLast = orders.OrderBy(order => (object?)key(order) is null or "");
        return descending ? emptyLast.ThenByDescending(key, comparer) : emptyLast.ThenBy(key, comparer);
    }
}
