using System.Text.Json.Serialization;

namespace DataTable.Blazor;

/// <summary>
/// Everything that decides which rows are shown. It has the same JSON form as the query of
/// the web component, so an ASP.NET Core endpoint can take it as its body.
/// </summary>
/// <param name="Search">The search text, or an empty string.</param>
/// <param name="Filters">The active filters, in the order of the columns.</param>
/// <param name="Sort">The sort order, or null for the original order.</param>
/// <param name="Page">The page, starting at 1.</param>
/// <param name="PageSize">The rows per page, or null when all rows are asked for.</param>
public sealed record DataTableQuery(
    string Search,
    IReadOnlyList<DataTableFilter> Filters,
    DataTableSort? Sort,
    int Page,
    int? PageSize);

/// <summary>The filter of one column.</summary>
/// <param name="Field">The field of the column.</param>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(DataTableTextFilter), "text")]
[JsonDerivedType(typeof(DataTableChoicesFilter), "choices")]
[JsonDerivedType(typeof(DataTableNumberFilter), "number")]
[JsonDerivedType(typeof(DataTableDateFilter), "date")]
public abstract record DataTableFilter(string Field);

/// <summary>Text the value contains, without regard to case.</summary>
public sealed record DataTableTextFilter(string Field, string Value) : DataTableFilter(Field);

/// <summary>The value is one of these.</summary>
public sealed record DataTableChoicesFilter(string Field, IReadOnlyList<string> Values) : DataTableFilter(Field);

/// <summary>A range of numbers. Both ends belong to it; null means no limit.</summary>
public sealed record DataTableNumberFilter(string Field, double? From, double? To) : DataTableFilter(Field);

/// <summary>A range of dates. Both ends belong to it; null means no limit.</summary>
public sealed record DataTableDateFilter(string Field, DateOnly? From, DateOnly? To) : DataTableFilter(Field);

/// <summary>The column the rows are sorted by.</summary>
public sealed record DataTableSort(string Field, DataTableSortDirection Direction);

/// <summary>Ascending or descending.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<DataTableSortDirection>))]
public enum DataTableSortDirection
{
    /// <summary>Smallest first.</summary>
    [JsonStringEnumMemberName("asc")] Ascending,

    /// <summary>Largest first.</summary>
    [JsonStringEnumMemberName("desc")] Descending,
}

/// <summary>One page of rows.</summary>
/// <param name="Rows">The rows of the page.</param>
/// <param name="Total">The number of rows that match the search and the filters, on all pages.</param>
public sealed record DataTableResult<TRow>(IReadOnlyList<TRow> Rows, int Total);
