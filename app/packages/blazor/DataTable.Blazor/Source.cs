using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>What a Server source is asked for: the user's current choices.</summary>
/// <param name="Page">Counted from 1.</param>
/// <param name="PageSize">How many rows a page holds. Null when the user chose all rows on one page.</param>
/// <param name="Sort">The Sort order, the first column first. Empty for the Original order.</param>
/// <param name="Search">The Search text, without spaces at its ends. Empty when there is none.</param>
/// <param name="Filters">One for each Active filter, in the order of the columns. A row has to match all of them.</param>
public sealed record Query(int Page, [property: JsonConverter(typeof(PageSizeConverter))] int? PageSize,
    IReadOnlyList<SortedColumn> Sort, string Search, IReadOnlyList<Filter> Filters);

/// <summary>The condition of one Active filter. Which of these it has follows the column's type.
/// <paramref name="Field"/> is as the <see cref="Column"/> has it.</summary>
/// <param name="Text">For a text column: the value contains this.</param>
/// <param name="Values">For a status column: the value is one of these Choices.</param>
/// <param name="From">For a number or date column: the lower end of a range, included. A number is written with "." as
/// its decimal sign and no grouping, a date as year-month-day.</param>
/// <param name="To">The upper end, included, written as <paramref name="From"/>. One end may be left out.</param>
public sealed record Filter(string Field, string? Text = null, IReadOnlyList<string>? Values = null,
    [property: JsonConverter(typeof(RangeEndConverter))] string? From = null,
    [property: JsonConverter(typeof(RangeEndConverter))] string? To = null);

/// <summary>One column of the Sort order. <paramref name="Field"/> is as the <see cref="Column"/> has it.</summary>
public sealed record SortedColumn(string Field, SortDirection Direction);

[JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
public enum SortDirection
{
    [JsonStringEnumMemberName("ascending")] Ascending,
    [JsonStringEnumMemberName("descending")] Descending,
}

/// <summary>The rows of one page, and how many rows there are in all.</summary>
public sealed record Page<TRow>(IReadOnlyList<TRow> Rows, int Total);

/// <summary>An end of a range crosses as a number for a number column, and as text for a date.</summary>
internal sealed class RangeEndConverter : JsonConverter<string>
{
    public override string? Read(ref Utf8JsonReader reader, Type type, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String ? reader.GetString()
        : reader.TokenType == JsonTokenType.Number ? reader.GetDouble().ToString(CultureInfo.InvariantCulture)
        : throw new JsonException("An end of a range is a number or a date.");

    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
    {
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            writer.WriteNumberValue(number);
        else writer.WriteStringValue(value);
    }
}

/// <summary>A page size crosses as a number, or as "all".</summary>
internal sealed class PageSizeConverter : JsonConverter<int?>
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
