using TaskBoard.Contracts;

namespace TaskBoard.Web.Rules;

/// <summary>
/// There are two roles. The owner manages the members and can delete the board.
/// Members can do everything else, and so can the owner.
/// </summary>
public static class Permissions
{
    public static RuleError? ManageMembers(BoardRole role) =>
        role == BoardRole.Owner ? null : RuleError.Forbidden("Only the owner of the board can add or remove members.");

    public static RuleError? DeleteBoard(BoardRole role) =>
        role == BoardRole.Owner ? null : RuleError.Forbidden("Only the owner of the board can delete it.");
}
