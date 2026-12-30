using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

/// <summary>The query of the table, as a Server source receives it.</summary>
/// <param name="PageSize">Null for all rows on one page.</param>
public sealed record Query(int Page, [property: JsonRequired, JsonConverter(typeof(PageSizeConverter))] int? PageSize,
    IReadOnlyList<SortedColumn>? Sort = null, string? Search = null, IReadOnlyList<Filter>? Filters = null);

/// <summary>The condition of one Active filter: contained <c>text</c>, the chosen <c>values</c>, or a range
/// <c>from</c> one end <c>to</c> the other.</summary>
public sealed record Filter(string Field, string? Text = null, IReadOnlyList<string>? Values = null,
    [property: JsonConverter(typeof(RangeEndConverter))] string? From = null,
    [property: JsonConverter(typeof(RangeEndConverter))] string? To = null);

/// <summary>One column of the Sort order.</summary>
public sealed record SortedColumn(string Field, SortDirection Direction);

[JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
public enum SortDirection { Ascending, Descending }

/// <summary>One page of the orders, and how many there are in all.</summary>
public sealed record Page(IEnumerable<Order> Rows, int Total);

public sealed record Order(string Id, string Customer, string Country, string Status,
    string Ordered, string? Delivered, decimal Total, IReadOnlyList<Shipment> Shipments);

public sealed record Shipment(string Id, string Carrier, string Sent, decimal Weight, IReadOnlyList<Item> Items);

public sealed record Item(string Id, string Product, int Quantity, decimal Price);

/// <summary>
/// The demo's own version of the table's query logic (packages/element/src/query.ts).
/// The two must give the same rows in the same order; test/browser/same-rows.spec.ts compares them.
/// </summary>
static class Orders
{
    // Text order: as in English and ignoring case. The browser's collator takes neither width nor kind of kana for a
    // difference then, which .NET does unless told not to.
    private static readonly StringComparer TextOrder = StringComparer.Create(CultureInfo.GetCultureInfo("en"),
        CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth);

    // The Choices of the status column, in their order. Other values come after them, in Text order.
    private static readonly string[] Statuses = ["New", "Packed", "Shipped", "Delivered", "Returned"];

    private static readonly Comparer<string> StatusOrder = Comparer<string>.Create((a, b) =>
    {
        int Place(string status) => Array.IndexOf(Statuses, status) is var place and >= 0 ? place : Statuses.Length;
        return Place(a) != Place(b) ? Place(a) - Place(b) : TextOrder.Compare(a, b);
    });

    // What a filter on a column asks of an order, how orders sort by it, and, for a text column, what the search reads.
    private sealed record Column(Func<Filter, Func<Order, bool>?> Condition, Func<SortDirection, Comparison<Order>> Sorted,
        Func<Order, string>? Searched = null);

    // The columns of the orders, by their field. Names are matched whatever their case, as Blazor writes them its way.
    private static readonly Dictionary<string, Column> Columns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["id"] = Text(order => order.Id),
        ["customer"] = Text(order => order.Customer),
        ["country"] = Text(order => order.Country),
        ["status"] = new(filter => OneOf(order => order.Status, filter.Values), By(order => order.Status, StatusOrder)),
        ["ordered"] = Date(order => order.Ordered),
        ["delivered"] = Date(order => order.Delivered),
        ["total"] = new(filter => Numbers(order => order.Total, filter), By(order => order.Total, Comparer<decimal>.Default)),
    };

    private static Column Text(Func<Order, string> value) =>
        new(filter => Containing(value, filter.Text), By(value, TextOrder), value);

    // Year-month-day sorts as it is written. By the day alone, as a time of day is no part of a date.
    private static Column Date(Func<Order, string?> value) =>
        new(filter => Days(value, filter), By(order => Day(value(order)) ?? value(order), StringComparer.Ordinal));

    public static Page Run(IReadOnlyList<Order> orders, Query query)
    {
        var matches = Search(Matching(orders, query.Filters ?? []), query.Search);
        var sorted = Sort(matches, query.Sort ?? []);
        if (query.PageSize is not { } size) return new Page(sorted, matches.Count);
        var start = (int)Math.Min((query.Page - 1L) * size, matches.Count);
        return new Page(sorted.Skip(start).Take(size), matches.Count);
    }

    // The orders that match every filter on its column. An Empty value matches none.
    private static IReadOnlyList<Order> Matching(IReadOnlyList<Order> orders, IReadOnlyList<Filter> filters)
    {
        var conditions = filters.Select(Condition).OfType<Func<Order, bool>>().ToArray();
        return conditions.Length == 0 ? orders : [.. orders.Where(order => conditions.All(matches => matches(order)))];
    }

    // What a filter asks of an order. Null when it asks nothing, or names a column the orders do not have.
    private static Func<Order, bool>? Condition(Filter filter) =>
        Columns.GetValueOrDefault(filter.Field)?.Condition(filter);

    private static Func<Order, bool>? Containing(Func<Order, string> value, string? text)
    {
        var sought = text?.Trim();
        if (string.IsNullOrEmpty(sought)) return null;
        var holds = Holding(sought);
        return order => holds(value(order));
    }

    private static Func<Order, bool>? OneOf(Func<Order, string> value, IReadOnlyList<string>? chosen) =>
        chosen is not { Count: > 0 } ? null : order => chosen.Contains(value(order));

    // A range includes both its ends, and either may be left out. An Empty value is in none.
    private static Func<Order, bool>? Days(Func<Order, string?> value, Filter filter)
    {
        var (from, to) = (Day(filter.From), Day(filter.To));
        if (from is null && to is null) return null;
        return order => Day(value(order)) is { } day
            && (from is null || string.CompareOrdinal(day, from) >= 0)
            && (to is null || string.CompareOrdinal(day, to) <= 0);
    }

    // The calendar date, year-month-day, without any time of day. Null for what is not written so.
    private static string? Day(string? value) =>
        value is not null && Regex.Match(value, "^[0-9]{4}-[0-9]{2}-[0-9]{2}") is { Success: true } day ? day.Value : null;

    // Compared as the script does it, in double precision.
    private static Func<Order, bool>? Numbers(Func<Order, decimal> value, Filter filter)
    {
        var (from, to) = (Number(filter.From), Number(filter.To));
        if (from is null && to is null) return null;
        // Nothing compares with a missing end.
        return order => (double)value(order) is var number && !(number < from) && !(number > to);
    }

    private static double? Number(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;

    // Tells whether a value contains the text, ignoring only case.
    private static Func<string?, bool> Holding(string text)
    {
        var sought = Fold(text);
        return value => value is not null && Fold(value).Contains(sought, StringComparison.Ordinal);
    }

    // The same however a text is cased, as the browser folds it: upper case, then lower case. Unicode also folds
    // together the three pairs replaced here, which have no upper and lower case to do it by.
    private static string Fold(string text) => text.ToUpperInvariant().ToLowerInvariant()
        .Replace('\uFB05', '\uFB06').Replace('\u1FD3', '\u0390').Replace('\u1FE3', '\u03B0');

    // The orders that hold the text within a single value of a text column, their own or that of a shipment or item
    // under them. Spaces at the ends of the text are removed and only case is ignored.
    private static IReadOnlyList<Order> Search(IReadOnlyList<Order> orders, string? search)
    {
        var text = search?.Trim();
        if (string.IsNullOrEmpty(text)) return orders;
        var found = Holding(text);
        var own = Columns.Values.Select(column => column.Searched).OfType<Func<Order, string>>().ToArray();
        return
        [
            .. orders.Where(order => own.Any(value => found(value(order)))
                || order.Shipments.Any(shipment => found(shipment.Id) || found(shipment.Carrier)
                    || shipment.Items.Any(item => found(item.Id) || found(item.Product)))),
        ];
    }

    private static IEnumerable<Order> Sort(IReadOnlyList<Order> orders, IReadOnlyList<SortedColumn> sort)
    {
        // A column the orders do not have is passed over.
        var keys = sort.Select(sorted => Columns.GetValueOrDefault(sorted.Field)?.Sorted(sorted.Direction))
            .OfType<Comparison<Order>>().ToArray();
        if (keys.Length == 0) return orders;
        // OrderBy is stable, so rows equal in every column keep the Original order.
        return orders.Order(Comparer<Order>.Create((a, b) =>
        {
            foreach (var compare in keys)
            {
                var order = compare(a, b);
                if (order != 0) return order;
            }
            return 0;
        }));
    }

    private static Func<SortDirection, Comparison<Order>> By<T>(Func<Order, T?> value, IComparer<T> order) => direction =>
    {
        var sign = direction == SortDirection.Descending ? -1 : 1;
        return (a, b) =>
        {
            var (x, y) = (value(a), value(b));
            // Empty values come last, in both directions.
            var emptyX = x is null || x.Equals(string.Empty);
            var emptyY = y is null || y.Equals(string.Empty);
            if (emptyX || emptyY) return emptyX.CompareTo(emptyY);
            return sign * order.Compare(x, y);
        };
    };
}

/// <summary>An end of a range crosses as a number, or as a date written year-month-day.</summary>
sealed class RangeEndConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String ? reader.GetString()
        : reader.TokenType == JsonTokenType.Number ? reader.GetDouble().ToString(CultureInfo.InvariantCulture)
        : throw new JsonException("An end of a range is a number or a date.");

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value);
}

/// <summary>A page size crosses as a number, or as "all".</summary>
sealed class PageSizeConverter : JsonConverter<int?>
{
    public override bool HandleNull => true;

    public override int? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String && reader.ValueTextEquals("all") ? null
        : reader.TokenType == JsonTokenType.Number && reader.TryGetInt32(out var size) ? size
        : throw new JsonException("A page size is a number or \"all\".");

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is { } size) writer.WriteNumberValue(size);
        else writer.WriteStringValue("all");
    }
}
