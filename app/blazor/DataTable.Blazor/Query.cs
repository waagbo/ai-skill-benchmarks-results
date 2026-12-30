using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>The direction of a sort order.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableSortDirection>))]
public enum DataTableSortDirection
{
    /// <summary>Smallest first.</summary>
    [JsonStringEnumMemberName("asc")] Ascending,

    /// <summary>Largest first.</summary>
    [JsonStringEnumMemberName("desc")] Descending,
}

/// <summary>The column that the rows are sorted by.</summary>
public sealed record DataTableSort
{
    /// <summary>The field of the column.</summary>
    public required string Field { get; init; }

    /// <summary>The direction.</summary>
    public required DataTableSortDirection Direction { get; init; }
}

/// <summary>A filter of one column.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DataTableTextFilter), "text")]
[JsonDerivedType(typeof(DataTableChoicesFilter), "choices")]
[JsonDerivedType(typeof(DataTableNumberFilter), "number")]
[JsonDerivedType(typeof(DataTableDateFilter), "date")]
public abstract record DataTableFilter
{
    /// <summary>The field of the column.</summary>
    public required string Field { get; init; }
}

/// <summary>The value contains the text, ignoring upper and lower case.</summary>
public sealed record DataTableTextFilter : DataTableFilter
{
    /// <summary>The text to find.</summary>
    public required string Text { get; init; }
}

/// <summary>The value is one of the choices.</summary>
public sealed record DataTableChoicesFilter : DataTableFilter
{
    /// <summary>The chosen values.</summary>
    public required IReadOnlyList<string> Values { get; init; }
}

/// <summary>The number is in the range. Both ends belong to it.</summary>
public sealed record DataTableNumberFilter : DataTableFilter
{
    /// <summary>The lowest number, or null for no limit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? From { get; init; }

    /// <summary>The highest number, or null for no limit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? To { get; init; }
}

/// <summary>The date is in the range. Both ends belong to it.</summary>
public sealed record DataTableDateFilter : DataTableFilter
{
    /// <summary>The first day, or null for no limit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? From { get; init; }

    /// <summary>The last day, or null for no limit.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DateOnly? To { get; init; }
}

/// <summary>Everything that decides which rows the table shows.</summary>
public sealed record DataTableQuery
{
    /// <summary>The text of the search field.</summary>
    public string Search { get; init; } = "";

    /// <summary>At most one filter for each column.</summary>
    public IReadOnlyList<DataTableFilter> Filters { get; init; } = [];

    /// <summary>Null for the original order.</summary>
    public DataTableSort? Sort { get; init; }

    /// <summary>The first page is 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>The rows on a page, or null for all rows.</summary>
    [JsonConverter(typeof(PageSizeConverter))]
    public int? PageSize { get; init; } = 25;
}

/// <summary>One page of rows, as <c>Source</c> returns it.</summary>
/// <param name="Rows">The rows of the page.</param>
/// <param name="Total">The number of matching rows on all pages.</param>
public sealed record DataTablePage<TRow>(IReadOnlyList<TRow> Rows, int Total);

/// <summary>In JSON, all rows on one page is <c>"all"</c>.</summary>
internal sealed class PageSizeConverter : JsonConverter<int?>
{
    public override bool HandleNull => true;

    public override int? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.Number => reader.GetInt32(),
            JsonTokenType.String when reader.GetString() == "all" => null,
            _ => throw new JsonException("A page size is a number or \"all\"."),
        };

    public override void Write(Utf8JsonWriter writer, int? value, JsonSerializerOptions options)
    {
        if (value is { } size) writer.WriteNumberValue(size);
        else writer.WriteStringValue("all");
    }
}
