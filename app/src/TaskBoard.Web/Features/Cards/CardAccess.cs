using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Cards;

internal static class CardAccess
{
    /// <summary>Locks the board a card is on.</summary>
    /// <returns>Null when this user has no such card, which the caller answers with 404.</returns>
    public static async Task<(BoardLock Lock, Guid BoardId)?> LockBoardOfCardAsync(
        this BoardDbContext db, Guid cardId, Guid userId, CancellationToken cancellationToken)
    {
        var boardId = await db.Cards.Where(c => c.Id == cardId).Select(c => (Guid?)c.List.BoardId)
            .SingleOrDefaultAsync(cancellationToken);
        if (boardId is null)
        {
            return null;
        }

        var boardLock = await db.LockBoardAsync(boardId.Value, userId, cancellationToken);
        return boardLock is null ? null : (boardLock, boardId.Value);
    }

    /// <summary>The cards that are on the board, in order.</summary>
    public static Task<List<Card>> CardsInListAsync(
        this BoardDbContext db, Guid listId, CancellationToken cancellationToken) =>
        db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
}
