using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

public static class BoardTransaction
{
    /// <summary>
    /// Runs a change while holding a lock on the board row. Two people who move cards at the same time
    /// then take turns, so positions and card versions stay correct.
    /// </summary>
    public static Task<IResult> ChangeBoardAsync(this AppDbContext db, Guid boardId, Func<Task<IResult>> change)
    {
        // Aspire retries transient database errors, and a retry must run the whole transaction again.
        return db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();

            var locked = await db.Database
                .SqlQuery<int>($"""SELECT 1 AS "Value" FROM "Boards" WHERE "Id" = {boardId} FOR UPDATE""")
                .ToListAsync();
            if (locked.Count == 0)
            {
                return Results.NotFound();
            }

            var result = await change();
            await transaction.CommitAsync();
            return result;
        });
    }
}
