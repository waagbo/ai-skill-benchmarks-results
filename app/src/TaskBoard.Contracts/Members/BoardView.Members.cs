using TaskBoard.Rules;

namespace TaskBoard.Contracts;

public sealed partial record BoardView
{
    /// <summary>What the User is on this Board, or null if they are not a Member of it.</summary>
    public BoardRole? RoleOf(Guid userId) => Members.FirstOrDefault(member => member.UserId == userId)?.Role;
}
