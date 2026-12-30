using System.Globalization;
using System.Text.Json;

namespace DataTable.Demo;

/// <summary>Bad input. The message is short, says what is wrong and goes to the caller.</summary>
public sealed class BadQueryException(string message) : Exception(message);

public sealed record OrderFilter(OrderColumn Column, string? Text = null, IReadOnlySet<string>? Values = null, double? From = null, double? To = null, string? FromDate = null, string? ToDate = null);

public sealed record OrderSort(OrderColumn Column, bool Descending);

/// <summary>What the component asks a server for, read strictly. A page size of null is all rows.</summary>
public sealed record OrderQuery(string Search, IReadOnlyList<OrderFilter> Filters, IReadOnlyList<OrderSort> Sort, int Page, int? PageSize)
{
    public const int MaxText = 200;

    public static OrderQuery Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            throw new BadQueryException("The request is not valid JSON.");
        }
        // Reading a string with half a surrogate pair in it.
        catch (InvalidOperationException)
        {
            throw new BadQueryException("The request has text that is not valid.");
        }
    }

    private static OrderQuery Read(JsonElement root)
    {
        var search = "";
        IReadOnlyList<OrderFilter> filters = [];
        IReadOnlyList<OrderSort> sort = [];
        var page = 1;
        int? size = 25;
        foreach (var (name, value) in Members(root, "The request"))
        {
            switch (name)
            {
                case "search": search = Text(value, "The search"); break;
                case "filters": filters = [.. Members(value, "The filters").Select(f => Filter(f.Name, f.Value))]; break;
                case "sort": sort = Sorting(value); break;
                case "page":
                    if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out page) || page < 1) throw new BadQueryException("The page is a whole number from 1.");
                    break;
                case "pageSize": size = Size(value); break;
                default: throw new BadQueryException("The request has an unknown member.");
            }
        }
        return new(search, filters, sort, page, size);
    }

    /// <summary>The members of an object, none of them twice.</summary>
    private static List<(string Name, JsonElement Value)> Members(JsonElement value, string what)
    {
        if (value.ValueKind != JsonValueKind.Object) throw new BadQueryException($"{what} must be an object.");
        var members = value.EnumerateObject().Select(p => (p.Name, p.Value)).ToList();
        if (members.Select(m => m.Name).Distinct(StringComparer.Ordinal).Count() != members.Count) throw new BadQueryException($"{what} names a member twice.");
        return members;
    }

    private static string Text(JsonElement value, string what)
    {
        if (value.ValueKind != JsonValueKind.String) throw new BadQueryException($"{what} must be text.");
        var text = value.GetString()!;
        return text.Length <= MaxText ? text : throw new BadQueryException($"{what} takes at most {MaxText} characters.");
    }

    private static OrderColumn Column(string field) =>
        OrderColumns.All.TryGetValue(field, out var column) ? column : throw new BadQueryException("There is no such column.");

    private static OrderFilter Filter(string field, JsonElement value)
    {
        var filter = new OrderFilter(Column(field));
        foreach (var (name, member) in Members(value, "A filter"))
        {
            filter = (filter.Column.Type, name) switch
            {
                (ColumnType.Text, "text") => filter with { Text = Text(member, "A text filter") },
                (ColumnType.Status, "values") => filter with { Values = Statuses(member) },
                (ColumnType.Number, "from") => filter with { From = Number(member) },
                (ColumnType.Number, "to") => filter with { To = Number(member) },
                (ColumnType.Date, "from") => filter with { FromDate = Date(member) },
                (ColumnType.Date, "to") => filter with { ToDate = Date(member) },
                _ => throw new BadQueryException("A filter does not fit its column."),
            };
        }
        return filter;
    }

    private static HashSet<string> Statuses(JsonElement value)
    {
        const string message = "A status filter is a list of known statuses.";
        if (value.ValueKind != JsonValueKind.Array) throw new BadQueryException(message);
        return [.. value.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.String && OrderColumns.Statuses.Contains(v.GetString()) ? v.GetString()! : throw new BadQueryException(message))];
    }

    private static double Number(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetDouble(out var number) && double.IsFinite(number)
            ? number
            : throw new BadQueryException("A number range takes numbers.");

    private static string Date(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && DateOnly.TryParseExact(value.GetString(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            ? value.GetString()!
            : throw new BadQueryException("A date range takes dates as YYYY-MM-DD.");

    private static List<OrderSort> Sorting(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Array) throw new BadQueryException("The sort order must be a list.");
        var sort = new List<OrderSort>();
        foreach (var entry in value.EnumerateArray())
        {
            var members = Members(entry, "A sorted column").ToDictionary(m => m.Name, m => m.Value);
            if (members.Count != 2 || !members.TryGetValue("field", out var field) || !members.TryGetValue("direction", out var direction) || field.ValueKind != JsonValueKind.String)
                throw new BadQueryException("A sorted column has a field and a direction.");
            var column = Column(field.GetString()!);
            if (sort.Any(s => s.Column == column)) throw new BadQueryException("A column is in the sort order twice.");
            var descending = (direction.ValueKind == JsonValueKind.String ? direction.GetString() : null) switch
            {
                "asc" => false,
                "desc" => true,
                _ => throw new BadQueryException("A direction is asc or desc."),
            };
            sort.Add(new(column, descending));
        }
        return sort;
    }

    private static int? Size(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.String && value.GetString() == "all") return null;
        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var size) && size is 10 or 25 or 50 or 100) return size;
        throw new BadQueryException("Rows per page is 10, 25, 50, 100 or all.");
    }
}
