using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>Decides how the values of a column are formatted, sorted and filtered.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableColumnType>))]
public enum DataTableColumnType
{
    /// <summary>Text. The search looks in columns of this type.</summary>
    [JsonStringEnumMemberName("text")] Text,

    /// <summary>Numbers, filtered by a range.</summary>
    [JsonStringEnumMemberName("number")] Number,

    /// <summary>Dates, filtered by a range.</summary>
    [JsonStringEnumMemberName("date")] Date,

    /// <summary>One of a number of values, filtered by choosing values.</summary>
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>A column of the table.</summary>
/// <param name="Field">
/// The name of the property in the JSON of a row: the property name in camelCase
/// (<c>Total</c> is <c>total</c>), unless <see cref="JsonPropertyNameAttribute"/> says otherwise.
/// </param>
/// <param name="Header">The column heading.</param>
/// <param name="Type">The type of the values.</param>
public sealed record DataTableColumn(string Field, string Header, DataTableColumnType Type = DataTableColumnType.Text)
{
    /// <summary>Number columns: the number of decimals. By default a value is shown as it is.</summary>
    public int? Decimals { get; init; }

    /// <summary>Status columns: the possible values.</summary>
    public IReadOnlyList<DataTableChoice>? Choices { get; init; }
}

/// <summary>A value a status column can have.</summary>
/// <param name="Value">The value in the rows.</param>
/// <param name="Color">The colour of the dot in front of the label.</param>
/// <param name="Label">Shown instead of the value.</param>
public sealed record DataTableChoice(string Value, string? Color = null, string? Label = null);

/// <summary>A table that opens below a row.</summary>
/// <param name="Field">The property of the parent row that holds the rows of this table.</param>
/// <param name="Columns">The columns of this table.</param>
public sealed record DataTableNested(string Field, IReadOnlyList<DataTableColumn> Columns)
{
    /// <summary>A table below the rows of this table.</summary>
    public DataTableNested? Nested { get; init; }

    /// <summary>What the rows are, for screen readers: "Shipments".</summary>
    public string? Label { get; init; }

    /// <summary>The property that identifies a row. Default: <c>id</c>.</summary>
    public string? RowId { get; init; }
}
