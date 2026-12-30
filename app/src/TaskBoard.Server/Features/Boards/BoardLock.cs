using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Boards;

public static class BoardLock
{
    /// <summary>
    /// Until the current transaction ends, others who lock this Board wait here. Used so that two requests
    /// do not give out the same rank or Label name.
    /// </summary>
    public static Task LockBoardAsync(this AppDbContext db, Guid boardId) =>
        db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Board" WHERE "Id" = {boardId} FOR NO KEY UPDATE""");
}
