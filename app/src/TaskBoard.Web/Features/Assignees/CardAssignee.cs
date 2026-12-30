using TaskBoard.Web.Features.Cards;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Web.Features.Assignees;

/// <summary>
/// A Member named on a Card as working on it. Only Members of the Card's Board ever are: whoever adds one checks
/// that under the Board lock, and removing a Member takes theirs away under the same lock.
/// </summary>
public sealed class CardAssignee
{
    public Guid CardId { get; set; }

    public Card Card { get; private set; } = null!;

    public Guid UserId { get; set; }

    public User User { get; private set; } = null!;
}
