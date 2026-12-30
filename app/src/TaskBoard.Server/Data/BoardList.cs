namespace TaskBoard.Server.Data;

/// <summary>A List of the glossary. The class is not called <c>List</c>, which C# has already.</summary>
public sealed class BoardList : IPositioned
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>The order on the board, lowest first.</summary>
    public int Position { get; set; }

    /// <summary>When the list was removed, or null (ADR 0002).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<Card> Cards { get; } = [];
}
