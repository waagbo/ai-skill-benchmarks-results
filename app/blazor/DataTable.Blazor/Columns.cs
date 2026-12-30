using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>What a column holds. It decides the format, the sort order and the filter.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableColumnType>))]
public enum DataTableColumnType
{
    /// <summary>Text, with a filter for a part of it.</summary>
    [JsonStringEnumMemberName("text")] Text,

    /// <summary>A number, with a range as filter.</summary>
    [JsonStringEnumMemberName("number")] Number,

    /// <summary>A date (<c>yyyy-MM-dd</c>), with a range as filter.</summary>
    [JsonStringEnumMemberName("date")] Date,

    /// <summary>One of a list of values, with a filter of choices.</summary>
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>The colour of the dot in front of a status.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableColor>))]
public enum DataTableColor
{
    /// <summary>Grey, the default.</summary>
    [JsonStringEnumMemberName("grey")] Grey,

    /// <summary>Purple.</summary>
    [JsonStringEnumMemberName("purple")] Purple,

    /// <summary>Blue.</summary>
    [JsonStringEnumMemberName("blue")] Blue,

    /// <summary>Green.</summary>
    [JsonStringEnumMemberName("green")] Green,

    /// <summary>Orange.</summary>
    [JsonStringEnumMemberName("orange")] Orange,

    /// <summary>Red.</summary>
    [JsonStringEnumMemberName("red")] Red,
}

/// <summary>One value that a status column can have.</summary>
public sealed record DataTableChoice
{
    /// <summary>A choice without label and colour.</summary>
    public DataTableChoice()
    {
    }

    /// <summary>A choice with its value, and with a colour.</summary>
    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public DataTableChoice(string value, DataTableColor color = DataTableColor.Grey)
    {
        Value = value;
        Color = color;
    }

    /// <summary>The value in the rows.</summary>
    public required string Value { get; init; }

    /// <summary>The text shown for the value. Default: the value.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    /// <summary>The colour of the dot.</summary>
    public DataTableColor Color { get; init; }
}

/// <summary>One column of a table.</summary>
public sealed record DataTableColumn
{
    /// <summary>The name of the property in camel case, as JSON writes it.</summary>
    public required string Field { get; init; }

    /// <summary>The column heading.</summary>
    public required string Header { get; init; }

    /// <summary>Default: text.</summary>
    public DataTableColumnType Type { get; init; }

    /// <summary>For numbers: the number of decimals to show.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Decimals { get; init; }

    /// <summary>For status: the values in their order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<DataTableChoice>? Choices { get; init; }
}

/// <summary>A table that a row can open to show.</summary>
public sealed record DataTableNested
{
    /// <summary>The property of the row that holds the nested rows, in camel case.</summary>
    public required string Field { get; init; }

    /// <summary>The columns of the nested table.</summary>
    public required IReadOnlyList<DataTableColumn> Columns { get; init; }

    /// <summary>The name of the table for screen readers.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Label { get; init; }

    /// <summary>The property that identifies a nested row. Default: <c>id</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RowId { get; init; }

    /// <summary>The table that a nested row can open.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public DataTableNested? Nested { get; init; }
}
