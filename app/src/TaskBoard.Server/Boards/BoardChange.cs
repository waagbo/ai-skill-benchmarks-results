using System.Data;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

/// <summary>
/// Changes to what must hold across the rows of one board run one at a time: the order of its lists and
/// cards, that a label name is used once, and that a user is a member once. Whatever reads positions, or which
/// lists, cards, labels and members are on a board, in order to write them goes through here: adding, moving,
/// removing, restoring, renaming.
/// </summary>
public static class BoardChange
{
    /// <summary>
    /// Runs the change in one transaction, after the other changes to this board, and saves what it
    /// changed. The change must read what it needs itself: anything read before may be out of date.
    /// </summary>
    public static async Task<IResult> ChangeAsync(
        AppDbContext db, Guid boardId, Func<Task<IResult>> change, CancellationToken cancel)
    {
        // Read committed: whoever waited for the lock then reads what the one before wrote.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancel);

        // The lock on the board's row is held until the commit, so whoever comes next waits here. It does
        // not hold up what only refers to the board.
        await db.Database.ExecuteSqlAsync(
            $"""select 1 from "Boards" where "Id" = {boardId} for no key update""", cancel);

        var answer = await change();

        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return answer;
    }

    /// <summary>The position after the last of these, where a new one goes. Ask inside a change.</summary>
    public static async Task<int> NextPositionAsync<T>(IQueryable<T> siblings, CancellationToken cancel)
        where T : class, IPositioned =>
        (await siblings.MaxAsync(row => (int?)row.Position, cancel) ?? -1) + 1;

    /// <summary>Numbers the positions from zero, in this order. It does not change a card's version.</summary>
    public static void Renumber(IEnumerable<IPositioned> ordered)
    {
        var position = 0;
        foreach (var item in ordered)
        {
            item.Position = position++;
        }
    }
}
