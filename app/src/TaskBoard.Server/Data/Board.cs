using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data;

public sealed class Board
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>When the board was deleted, or null (ADR 0002).</summary>
    public DateTimeOffset? ArchivedAt { get; set; }

    public List<BoardMember> Members { get; } = [];

    public List<BoardList> Lists { get; } = [];

    public List<Label> Labels { get; } = [];
}

public sealed class BoardMember
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public BoardRole Role { get; set; }

    public Board Board { get; set; } = null!;

    public AppUser User { get; set; } = null!;
}
