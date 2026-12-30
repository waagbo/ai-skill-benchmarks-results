using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Lists;

public static class ListQueries
{
    /// <summary>The Lists a Board shows, in order.</summary>
    public static IQueryable<BoardList> ListsOf(this AppDbContext database, Guid boardId) =>
        database.Lists
            .Where(list => list.BoardId == boardId && !list.Removed)
            .OrderBy(list => list.Position).ThenBy(list => list.Id);
}
