namespace TaskBoard.Contracts;

public static partial class ApiRoutes
{
    public const string Boards = "/api/boards";

    /// <summary>One board, as the server's route pattern. Clients use <see cref="BoardById"/>.</summary>
    public const string Board = Boards + "/{boardId:guid}";

    public static string BoardById(Guid boardId) => $"{Boards}/{boardId}";
}
