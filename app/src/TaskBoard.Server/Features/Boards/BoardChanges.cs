using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Boards;

public static class BoardChanges
{
    /// <summary>
    /// Every change that depends on what the board holds goes through here: lists added, moved or removed, cards
    /// added, moved, saved, archived or restored, labels, and members. Such changes to one board run one at a time,
    /// so each one reads what the one before it stored.
    /// Answers 404 for a board the user cannot see; otherwise runs <paramref name="change"/> in a transaction
    /// and commits what it saved.
    /// </summary>
    public static async Task<IResult> ChangeBoardAsync(
        this AppDbContext db, Guid boardId, Guid userId, Func<Task<IResult>> change, CancellationToken cancel)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancel);

        // Rewriting the board's row as it is locks it until the transaction ends.
        var visible = db.Boards.VisibleTo(userId).Where(board => board.Id == boardId);
        var locked = await visible.ExecuteUpdateAsync(board => board.SetProperty(b => b.Name, b => b.Name), cancel);
        // Asked again in a query of its own: a statement that waited for the lock still goes by who was a member
        // when it started, and the user may have been removed meanwhile.
        if (locked == 0 || !await visible.AnyAsync(cancel))
        {
            return Results.NotFound();
        }

        var result = await change();
        await transaction.CommitAsync(cancel);
        return result;
    }
}
