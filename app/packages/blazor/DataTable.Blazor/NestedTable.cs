namespace DataTable.Blazor;

/// <summary>What lies under each row of a table: its Nested table. There are at most two levels of them.</summary>
/// <param name="Field">The property of a row that holds the rows under it, as <c>nameof</c> gives it.</param>
public sealed record NestedTable(string Field, IReadOnlyList<Column> Columns)
{
    /// <summary>The same again, for the rows of this table. Left out below the second level.</summary>
    public NestedTable? Nested { get; init; }
}
