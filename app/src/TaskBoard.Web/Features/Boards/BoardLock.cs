using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

public static class BoardLock
{
    /// <summary>
    /// Starts a transaction that holds the board row. Everything that places cards, changes lists or changes
    /// who is on the board takes it, so what is checked inside still holds when it is written. Returns null
    /// when the user lost access while waiting: the board was deleted or the membership removed.
    /// </summary>
    public static async Task<IDbContextTransaction?> LockBoardAsync(
        this AppDbContext db, BoardAccess access, Guid boardId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", ct);
        if (await access.Boards.AnyAsync(board => board.Id == boardId, ct))
        {
            return transaction;
        }

        await transaction.DisposeAsync();
        return null;
    }

    /// <summary>Gives the list's cards on the board consecutive positions in the given order.</summary>
    public static void Renumber(IEnumerable<Card> cards, IReadOnlyList<Guid> order)
    {
        foreach (var card in cards)
        {
            var position = order.ToList().IndexOf(card.Id);
            if (position >= 0)
            {
                card.Position = position;
            }
        }
    }
}
