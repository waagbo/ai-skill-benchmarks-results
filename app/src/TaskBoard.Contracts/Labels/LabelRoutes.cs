namespace TaskBoard.Contracts;

public static partial class ApiRoutes
{
    /// <summary>The labels of a board: POST creates one. Clients use <see cref="LabelsOf"/>.</summary>
    public const string Labels = Boards + "/{boardId:guid}/labels";

    /// <summary>One label: PUT renames it. There is no way to remove one. Clients use <see cref="LabelById"/>.</summary>
    public const string OneLabel = Labels + "/{labelId:guid}";

    public static string LabelsOf(Guid boardId) => $"{BoardById(boardId)}/labels";

    public static string LabelById(Guid boardId, Guid labelId) => $"{LabelsOf(boardId)}/{labelId}";
}
