namespace TaskBoard.Web.Features.Labels;

public static class LabelQueries
{
    /// <summary>A Board's Labels, in name order.</summary>
    public static IQueryable<Label> OfBoard(this IQueryable<Label> labels, Guid boardId) =>
        labels.Where(label => label.BoardId == boardId).OrderBy(label => label.Name).ThenBy(label => label.Id);
}
