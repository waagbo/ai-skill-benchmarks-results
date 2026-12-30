using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

/// <summary>Who may reach a board, and how a board is changed.</summary>
public static class BoardAccess
{
    /// <summary>One answer for a board that does not exist, is deleted or is not (or no longer) the asker's.</summary>
    public static IResult BoardNotFound() => Problems.Of(
        StatusCodes.Status404NotFound,
        ErrorCodes.BoardNotFound,
        "This board does not exist, was deleted, or you are no longer on it.");

    public static IQueryable<Board> ReachableBy(this IQueryable<Board> boards, Guid userId) =>
        boards.Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));

    /// <summary>
    /// Makes one change to a board, all of it or nothing. The board's row is locked meanwhile, so changes to a
    /// board happen one after another and each one sees what the one before it did. A refusal saves nothing.
    /// </summary>
    public static async Task<IResult> ChangeBoardAsync(
        this AppDbContext db,
        Guid boardId,
        Guid userId,
        Func<Board, Task<IResult>> change,
        CancellationToken cancellation)
    {
        if (!await db.Boards.ReachableBy(userId).AnyAsync(b => b.Id == boardId, cancellation))
        {
            return BoardNotFound();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellation);
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""", cancellation);

        // Asked again: the board or the membership may have gone while this request waited for the lock.
        var board = await db.Boards.ReachableBy(userId).SingleOrDefaultAsync(b => b.Id == boardId, cancellation);
        if (board is null)
        {
            return BoardNotFound();
        }

        // The role is read under the lock too: it is the owner who changes it, through this same method.
        if (await db.BoardMembers.AnyAsync(
            m => m.BoardId == boardId && m.UserId == userId && m.IsViewer, cancellation))
        {
            return Refusals.ViewerOnly();
        }

        var result = await change(board);
        if (result is not IStatusCodeHttpResult { StatusCode: >= 400 })
        {
            // Only what changes something raises the revision: a repeated delete or a drop in place does not.
            if (db.ChangeTracker.HasChanges())
            {
                board.Revision++;
            }

            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
        }

        return result;
    }
}
