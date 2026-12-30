namespace TaskBoard.Web.Features.Lists;

public static class ListQueries
{
    /// <summary>A Board's Lists, left to right. Removed Lists are not among them.</summary>
    public static IQueryable<BoardList> OfBoard(this IQueryable<BoardList> lists, Guid boardId) =>
        lists.Where(list => list.BoardId == boardId && !list.IsRemoved).OrderBy(list => list.Position).ThenBy(list => list.Id);
}
