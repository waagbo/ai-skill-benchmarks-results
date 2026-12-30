namespace TaskBoard.Data.Entities;

/// <summary>A list on a board. Named BoardList to keep clear of <see cref="List{T}"/>.</summary>
public class BoardList
{
    public Guid Id { get; set; }

    public Guid BoardId { get; set; }

    public required string Name { get; set; }

    /// <summary>Order on the board, ascending.</summary>
    public int Position { get; set; }

    public Board Board { get; set; } = null!;

    public List<Card> Cards { get; } = [];
}
