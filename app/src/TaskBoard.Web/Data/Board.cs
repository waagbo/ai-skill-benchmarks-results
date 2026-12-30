using TaskBoard.Contracts;

namespace TaskBoard.Web.Data;

// Nothing here is ever deleted: removed things carry the time they were removed.

public sealed class Board
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public Guid OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public List<BoardMember> Members { get; } = [];
    public List<BoardList> Lists { get; } = [];
    public List<Label> Labels { get; } = [];
}

/// <summary>Everyone with access to a board, the owner included.</summary>
public sealed class BoardMember
{
    public Guid BoardId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}

public sealed class BoardList
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public int Position { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public List<Card> Cards { get; } = [];
}

public sealed class Label
{
    public Guid Id { get; set; }
    public Guid BoardId { get; set; }
    public required string Name { get; set; }
    public LabelColor Color { get; set; }
    public int Position { get; set; }
}
