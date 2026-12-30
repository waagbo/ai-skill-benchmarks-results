using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace TaskBoard.Web.Data;

internal static class BoardLock
{
    /// <summary>
    /// Starts a change to a board, its lists or its cards. Changes to one board take turns, so what a
    /// change reads stays true until it commits: a list cannot be removed while a card arrives in it, and
    /// two moves cannot number the same cards at once. Read the data to be changed after this returns.
    /// The board's revision goes up with the change, and not at all if the change is not committed.
    /// </summary>
    public static async Task<IDbContextTransaction> LockBoardAsync(this BoardDbContext db, Guid boardId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"""UPDATE "Boards" SET "Revision" = "Revision" + 1 WHERE "Id" = {boardId}""", ct);
        return transaction;
    }
}
