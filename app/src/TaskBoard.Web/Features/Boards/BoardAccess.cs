using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

public enum BoardAction
{
    /// <summary>See the board and change its lists, cards and labels.</summary>
    Contribute,
    ManageMembers,
    DeleteBoard,
}

public static class BoardAccess
{
    /// <param name="role">The caller's role on the board, or null when they are not on it.</param>
    public static bool Allows(BoardRole? role, BoardAction action) => role switch
    {
        BoardRole.Owner => true,
        BoardRole.Member => action == BoardAction.Contribute,
        _ => false,
    };

    // Every request for board data starts from one of these, so a non-member finds nothing.

    public static IQueryable<Board> VisibleTo(this IQueryable<Board> boards, Guid userId) =>
        boards.Where(board => board.DeletedAt == null && board.Members.Any(m => m.UserId == userId));
}
