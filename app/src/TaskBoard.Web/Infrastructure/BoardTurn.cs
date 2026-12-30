using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Infrastructure;

public static class BoardTurn
{
    /// <summary>
    /// Runs a write in a transaction that holds the Board's row, so that such writes on one Board take turns
    /// and each sees what the previous one left. Whatever puts a Card into a List, and removing a List, has
    /// to come through here: otherwise a Card can end up in a removed List. So does whatever sets the
    /// Position of a List, or two of them can end up with the same one.
    /// </summary>
    public static Task<IResult> InBoardTurnAsync(this AppDbContext db, Guid boardId, Func<Task<IResult>> write) =>
        // A transaction of our own has to be run through the strategy, which may repeat it.
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear(); // A repeat starts from what the database holds.
            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Boards" WHERE "Id" = {boardId} FOR NO KEY UPDATE""");
            var result = await write();
            await transaction.CommitAsync();
            return result;
        });
}
