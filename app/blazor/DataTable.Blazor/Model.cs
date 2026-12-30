using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

// What goes to and from the <data-table> element. The names in JSON are those of the element.

[JsonConverter(typeof(JsonStringEnumConverter<DataTableColumnType>))]
public enum DataTableColumnType
{
    [JsonStringEnumMemberName("text")] Text,
    [JsonStringEnumMemberName("number")] Number,
    [JsonStringEnumMemberName("date")] Date,
    /// <summary>One of a list of choices.</summary>
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>The colour of the dot beside a status.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableColor>))]
public enum DataTableColor
{
    [JsonStringEnumMemberName("grey")] Grey,
    [JsonStringEnumMemberName("purple")] Purple,
    [JsonStringEnumMemberName("blue")] Blue,
    [JsonStringEnumMemberName("green")] Green,
    [JsonStringEnumMemberName("orange")] Orange,
}

public sealed record DataTableChoice(
    string Value,
    DataTableColor Color = DataTableColor.Grey,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Label = null);

/// <summary>
/// A column. <paramref name="Field"/> is the name of a property of the row as JSON has it:
/// <c>Customer</c> is <c>customer</c>.
/// </summary>
public sealed record DataTableColumn(string Field, string Header)
{
    public DataTableColumnType Type { get; init; }

    /// <summary>Number columns: how many decimals.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Decimals { get; init; }

    /// <summary>Status columns: the choices, in the order in which they sort.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<DataTableChoice>? Choices { get; init; }

    /// <summary>Width in pixels.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Width { get; init; }
}

/// <summary>A table inside an opened row. <paramref name="Field"/> holds the child rows.</summary>
public sealed record DataTableNested(string Field, IReadOnlyList<DataTableColumn> Columns)
{
    /// <summary>Names the table for screen readers.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DataTableNested? Nested { get; init; }
}

/// <summary>One end of a range: a number or a day.</summary>
[JsonConverter(typeof(DataTableBoundConverter))]
public readonly record struct DataTableBound
{
    private DataTableBound(double? number, DateOnly? date) => (Number, Date) = (number, date);

    public double? Number { get; }

    public DateOnly? Date { get; }

    public static implicit operator DataTableBound(double number) => new(number, null);

    public static implicit operator DataTableBound(DateOnly date) => new(null, date);
}

internal sealed class DataTableBoundConverter : JsonConverter<DataTableBound>
{
    public override DataTableBound Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.Number
            ? reader.GetDouble()
            : DateOnly.ParseExact(reader.GetString()!, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    public override void Write(Utf8JsonWriter writer, DataTableBound value, JsonSerializerOptions options)
    {
        if (value.Number is { } number) writer.WriteNumberValue(number);
        else writer.WriteStringValue(value.Date?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
    }
}

/// <summary>The filter of one column: text, chosen values or a range, by the type of the column.</summary>
public sealed record DataTableFilter
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Text { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Values { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DataTableBound? From { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DataTableBound? To { get; init; }
}

[JsonConverter(typeof(JsonStringEnumConverter<DataTableDirection>))]
public enum DataTableDirection
{
    [JsonStringEnumMemberName("asc")] Ascending,
    [JsonStringEnumMemberName("desc")] Descending,
}

public sealed record DataTableSort(string Field, DataTableDirection Direction = DataTableDirection.Ascending);

/// <summary>What the table shows. It is also what <c>LoadRows</c> is asked for.</summary>
public sealed record DataTableView
{
    /// <summary>The <see cref="PageSize"/> for all rows on one page.</summary>
    public const int All = 0;

    public string Search { get; init; } = "";

    public IReadOnlyDictionary<string, DataTableFilter> Filters { get; init; } = new Dictionary<string, DataTableFilter>();

    /// <summary>The first column first. Empty is the original order.</summary>
    public IReadOnlyList<DataTableSort> Sort { get; init; } = [];

    /// <summary>1 is the first page.</summary>
    public int Page { get; init; } = 1;

    /// <summary>10, 25, 50, 100 or <see cref="All"/>.</summary>
    [JsonConverter(typeof(DataTablePageSizeConverter))]
    public int PageSize { get; init; } = 25;
}

/// <summary>All rows is <c>"all"</c> in the element and 0 here.</summary>
internal sealed class DataTablePageSizeConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType == JsonTokenType.String ? DataTableView.All : reader.GetInt32();

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        if (value == DataTableView.All) writer.WriteStringValue("all");
        else writer.WriteNumberValue(value);
    }
}

/// <summary>One page from a server: its rows, and how many rows match in all.</summary>
public sealed record DataTablePage<TRow>(IReadOnlyList<TRow> Rows, int Total);
