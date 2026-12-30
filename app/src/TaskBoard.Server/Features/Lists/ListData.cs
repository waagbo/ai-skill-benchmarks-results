using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Lists;

public static class ListData
{
    /// <returns>The Lists of the Board, without the removed ones.</returns>
    public static IQueryable<BoardList> ListsOn(this AppDbContext db, Guid boardId) =>
        db.Set<BoardList>().Where(l => l.BoardId == boardId && !l.IsRemoved);

    /// <summary>
    /// Call, inside a transaction, before putting a Card into a List. Until the transaction ends the
    /// List cannot be removed, so a Card never ends up hidden in a removed List.
    /// </summary>
    /// <returns>False when the Board has no such List, or it has been removed.</returns>
    public static async Task<bool> HoldListAsync(this AppDbContext db, Guid boardId, Guid listId) =>
        (await db.Set<BoardList>()
            .FromSql($"""SELECT * FROM "Lists" WHERE "Id" = {listId} AND "BoardId" = {boardId} AND NOT "IsRemoved" FOR SHARE""")
            .AsNoTracking()
            .ToListAsync()).Count > 0;
}
