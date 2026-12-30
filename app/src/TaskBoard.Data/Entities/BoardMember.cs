using TaskBoard.Shared;

namespace TaskBoard.Data.Entities;

/// <summary>A user's place on a board. A board has at most one owner.</summary>
public class BoardMember
{
    public Guid BoardId { get; set; }

    public Guid UserId { get; set; }

    public BoardRole Role { get; set; }

    /// <summary>
    /// Set when the owner removes the member, and cleared when the owner adds the user again.
    /// A removed member has no access to the board. Their card assignments are kept but not shown.
    /// </summary>
    public DateTimeOffset? RemovedAt { get; set; }

    public Board Board { get; set; } = null!;

    public User User { get; set; } = null!;
}
