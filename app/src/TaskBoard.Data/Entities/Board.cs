namespace TaskBoard.Data.Entities;

public class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>Set when the owner deletes the board. The rows are kept.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public List<BoardMember> Members { get; } = [];

    public List<BoardList> Lists { get; } = [];

    public List<Label> Labels { get; } = [];
}
