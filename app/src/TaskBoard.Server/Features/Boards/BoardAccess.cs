using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Boards;

public static class BoardAccess
{
    /// <summary>
    /// The boards this user belongs to. Every query for a board starts here, so that a board you are not a
    /// member of, or a deleted one, looks the same as one that does not exist.
    /// </summary>
    public static IQueryable<Board> VisibleTo(this IQueryable<Board> boards, Guid userId) =>
        boards.Where(board => !board.IsDeleted && board.Memberships.Any(m => m.UserId == userId));

    /// <summary>
    /// For what only the owner may do: null for the owner, and for another member the 403 to answer with.
    /// </summary>
    public static IResult? RefuseUnlessOwner(Guid ownerId, Guid userId) =>
        // Not Results.Forbid(), which leaves the answer to the sign-in scheme: the outcome is a plain 403.
        userId == ownerId ? null : Results.StatusCode(StatusCodes.Status403Forbidden);
}
