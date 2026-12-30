using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class BoardAccess
{
    /// <summary>The board, if it is not deleted and the user is a member of it. Callers answer 404 otherwise, so that boards stay hidden.</summary>
    public static Task<Board?> FindBoardAsync(this BoardDbContext db, Guid boardId, string userId) =>
        db.Boards.SingleOrDefaultAsync(b => b.Id == boardId && b.DeletedAt == null && b.Members.Any(m => m.UserId == userId));

    /// <summary>
    /// Runs a change to a board in a transaction that holds a lock on the board row,
    /// so that concurrent changes cannot produce duplicate or missing positions.
    /// </summary>
    public static async Task<IResult> ChangeBoardAsync(this BoardDbContext db, Guid boardId, string userId,
        Func<Board, Task<IResult>> change)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""");
        if (await db.FindBoardAsync(boardId, userId) is not { } board)
            return Results.NotFound();
        var result = await change(board);
        if (result is IStatusCodeHttpResult { StatusCode: >= 400 })
            return result;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }
}
