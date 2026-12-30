using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;

namespace TaskBoard.Web.Infrastructure;

public static class BoardLists
{
    /// <summary>The Lists on the Board, which leaves out removed ones.</summary>
    public static IQueryable<BoardList> ListsOn(this AppDbContext db, Guid boardId) =>
        db.Lists.Where(l => l.BoardId == boardId && !l.IsRemoved);
}
