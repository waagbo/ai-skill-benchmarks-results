using System.Data;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

/// <summary>Every request for a board passes here. It lets in members only.</summary>
public class BoardGate(AppDbContext db)
{
    /// <summary>
    /// Runs one change to a board. Changes to the same board run one after the other, and each one is saved
    /// whole or not at all. The change answers null when it succeeded, or the refusal.
    /// </summary>
    public async Task<IResult> ChangeAsync(
        Guid boardId, Guid userId, Func<Board, Task<IResult?>> change, CancellationToken cancel,
        bool ownerOnly = false, bool alsoDeleted = false)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancel);

        var board = await FindAsync(boardId, userId, cancel);
        // A deleted board exists only for its owner, and only to delete or restore it.
        if (board is null || (board.DeletedAt is not null && !(alsoDeleted && board.OwnerId == userId)))
        {
            return Refusals.BoardNotFound();
        }

        if (ownerOnly && board.OwnerId != userId)
        {
            return Refusals.NotOwner();
        }

        if (await change(board) is { } refusal)
        {
            return refusal;
        }

        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return Results.NoContent();
    }

    /// <summary>Reads from one board, all from the same moment.</summary>
    public async Task<IResult> ReadAsync<T>(Guid boardId, Guid userId, Func<Board, Task<T>> read, CancellationToken cancel)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, cancel);
        var board = await FindAsync(boardId, userId, cancel);
        return board is null || board.DeletedAt is not null ? Refusals.BoardNotFound() : Results.Ok(await read(board));
    }

    private Task<Board?> FindAsync(Guid boardId, Guid userId, CancellationToken cancel) =>
        db.Boards.SingleOrDefaultAsync(b => b.Id == boardId && db.Members.Any(m => m.BoardId == b.Id && m.UserId == userId), cancel);
}
