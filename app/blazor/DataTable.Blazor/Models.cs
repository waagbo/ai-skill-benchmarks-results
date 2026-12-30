using System.Text.Json;
using System.Text.Json.Serialization;

namespace DataTable.Blazor;

// These types are written to JSON the way the web component reads and writes it, so a query
// can be sent to a server as it is and read there into the same type.

/// <summary>How the values of a column are formatted and filtered.</summary>
public enum DataTableColumnType
{
    /// <summary>Text, filtered by what it contains.</summary>
    [JsonStringEnumMemberName("text")] Text,

    /// <summary>A number, filtered by a range.</summary>
    [JsonStringEnumMemberName("number")] Number,

    /// <summary>A date (<c>DateOnly</c>, <c>DateTime</c> or <c>yyyy-MM-dd</c>), filtered by a range.</summary>
    [JsonStringEnumMemberName("date")] Date,

    /// <summary>One of a set of choices, shown with a coloured dot and filtered by choosing.</summary>
    [JsonStringEnumMemberName("status")] Status,
}

/// <summary>A choice of a status column.</summary>
/// <param name="Value">The value in the row.</param>
/// <param name="Label">What the user reads. The value when left out.</param>
/// <param name="Color">CSS colour of the dot.</param>
public sealed record DataTableOption(string Value, string? Label = null, string? Color = null);

/// <summary>A column of a table.</summary>
/// <param name="Field">The name of the property in JSON, such as <c>customer</c>.</param>
/// <param name="Header">The text of the column heading.</param>
/// <param name="Type">How the values are formatted and filtered.</param>
public sealed record DataTableColumn(
    string Field,
    string Header,
    [property: JsonConverter(typeof(JsonStringEnumConverter<DataTableColumnType>))] DataTableColumnType Type = DataTableColumnType.Text)
{
    /// <summary>Number columns: the number of decimals to show.</summary>
    public int? Decimals { get; init; }

    /// <summary>Status columns: the choices, in the order in which they sort.</summary>
    public IReadOnlyList<DataTableOption>? Options { get; init; }

    /// <summary>Whether the user can sort by this column.</summary>
    public bool Sortable { get; init; } = true;

    /// <summary>Whether the column has a filter. Nested tables never have filters.</summary>
    public bool Filterable { get; init; } = true;

    /// <summary>CSS width of the column.</summary>
    public string? Width { get; init; }
}

/// <summary>A table that opens below a row.</summary>
/// <param name="Field">The property of the parent row that holds the child rows.</param>
/// <param name="Columns">The columns of the child rows.</param>
public sealed record DataTableNested(string Field, IReadOnlyList<DataTableColumn> Columns)
{
    /// <summary>What the child rows are, such as "Shipments". Used to name the table and the button.</summary>
    public string? Label { get; init; }

    /// <summary>The property that identifies a child row. <c>id</c> when left out.</summary>
    public string? RowKey { get; init; }

    /// <summary>A table below the rows of this one.</summary>
    public DataTableNested? Nested { get; init; }
}

/// <summary>Ascending or descending.</summary>
public enum DataTableSortDirection
{
    /// <summary>Smallest first.</summary>
    [JsonStringEnumMemberName("asc")] Ascending,

    /// <summary>Largest first.</summary>
    [JsonStringEnumMemberName("desc")] Descending,
}

/// <summary>The sort order.</summary>
public sealed record DataTableSort(
    string Field,
    [property: JsonConverter(typeof(JsonStringEnumConverter<DataTableSortDirection>))] DataTableSortDirection Direction);

/// <summary>The filter of one column.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DataTableTextFilter), "text")]
[JsonDerivedType(typeof(DataTableStatusFilter), "status")]
[JsonDerivedType(typeof(DataTableNumberFilter), "number")]
[JsonDerivedType(typeof(DataTableDateFilter), "date")]
public abstract record DataTableFilter;

/// <summary>The text contains <paramref name="Value"/>, ignoring case.</summary>
public sealed record DataTableTextFilter(string Value) : DataTableFilter;

/// <summary>The value is one of <paramref name="Values"/>.</summary>
public sealed record DataTableStatusFilter(IReadOnlyList<string> Values) : DataTableFilter;

/// <summary>A range of numbers. Both ends belong to it, and either can be left open.</summary>
public sealed record DataTableNumberFilter(double? From = null, double? To = null) : DataTableFilter;

/// <summary>A range of dates. Both ends belong to it, and either can be left open.</summary>
public sealed record DataTableDateFilter(DateOnly? From = null, DateOnly? To = null) : DataTableFilter;

/// <summary>Everything that decides which rows are shown.</summary>
public sealed record DataTableQuery
{
    /// <summary>The value of <see cref="PageSize"/> for all rows on one page.</summary>
    public const int AllRows = 0;

    /// <summary>The text to find in any text column, ignoring case.</summary>
    public string Search { get; init; } = "";

    /// <summary>The active filters, by field. A row has to match all of them.</summary>
    public IReadOnlyDictionary<string, DataTableFilter> Filters { get; init; } = new Dictionary<string, DataTableFilter>();

    /// <summary>The sort order, or <c>null</c> for the original order.</summary>
    public DataTableSort? Sort { get; init; }

    /// <summary>The first page is 1.</summary>
    public int Page { get; init; } = 1;

    /// <summary>Rows per page, or <see cref="AllRows"/>.</summary>
    [JsonConverter(typeof(DataTablePageSizeConverter))]
    public int PageSize { get; init; } = 25;
}

/// <summary>One page of rows from a data source.</summary>
/// <param name="Rows">The rows of the requested page.</param>
/// <param name="Total">The number of rows that match the search and the filters.</param>
public sealed record DataTableResult<TRow>(IReadOnlyList<TRow> Rows, int Total);

/// <summary>Writes <see cref="DataTableQuery.AllRows"/> as <c>"all"</c>.</summary>
internal sealed class DataTablePageSizeConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number) return reader.GetInt32();
        if (reader.TokenType == JsonTokenType.String && reader.GetString() == "all") return DataTableQuery.AllRows;
        throw new JsonException("A page size is a number or \"all\".");
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        if (value == DataTableQuery.AllRows) writer.WriteStringValue("all");
        else writer.WriteNumberValue(value);
    }
}
