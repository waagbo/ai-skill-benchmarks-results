namespace TaskBoard.Web.Data.Entities;

/// <summary>A List. (Named to avoid clashing with <see cref="List{T}"/>.)</summary>
public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public Board Board { get; set; } = null!;
    public required string Name { get; set; }

    /// <summary>Sort key among the Board's Lists. Ascending; gaps are allowed.</summary>
    public int Position { get; set; }

    /// <summary>Removed Lists are kept and hidden.</summary>
    public bool IsRemoved { get; set; }

    public List<Card> Cards { get; } = [];
}
