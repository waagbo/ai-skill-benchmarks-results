using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

internal static class BoardLock
{
    /// <summary>
    /// Starts a transaction that holds a lock on the board. Everything that changes the order of lists or
    /// cards takes it, so those changes happen one at a time and see each other's result.
    /// </summary>
    public static async Task<IDbContextTransaction> LockBoardAsync(this BoardDbContext db, Guid boardId, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR NO KEY UPDATE""", ct);
        return transaction;
    }

    /// <summary>
    /// <see cref="LockBoardAsync"/> for a member's change. They may have been removed, or the board deleted,
    /// while the request waited for the lock, so membership is checked again. Null means "not found".
    /// </summary>
    public static async Task<IDbContextTransaction?> LockForMemberAsync(
        this BoardDbContext db, Guid boardId, Guid userId, CancellationToken ct)
    {
        var transaction = await db.LockBoardAsync(boardId, ct);
        if (await db.IsMemberAsync(boardId, userId, ct))
            return transaction;

        await transaction.DisposeAsync();
        return null;
    }
}
