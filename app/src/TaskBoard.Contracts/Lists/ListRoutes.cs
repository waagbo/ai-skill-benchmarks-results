namespace TaskBoard.Contracts;

public static partial class ApiRoutes
{
    /// <summary>The server's route patterns. Clients use <see cref="ListsOf"/> and its neighbours.</summary>
    public const string Lists = Board + "/lists";

    public const string OneList = Lists + "/{listId:guid}";

    public const string ListMove = OneList + "/move";

    public static string ListsOf(Guid boardId) => $"{BoardById(boardId)}/lists";

    public static string ListById(Guid boardId, Guid listId) => $"{ListsOf(boardId)}/{listId}";

    public static string ListMoveById(Guid boardId, Guid listId) => $"{ListById(boardId, listId)}/move";
}
