using TaskBoard.Rules;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Web.Features.Boards;

/// <summary>That a User belongs to a Board, and as what.</summary>
public sealed class Membership
{
    public Guid BoardId { get; set; }

    public Board Board { get; private set; } = null!;

    public Guid UserId { get; set; }

    public User User { get; private set; } = null!;

    public BoardRole Role { get; set; }
}
