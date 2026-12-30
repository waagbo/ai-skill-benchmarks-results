namespace TaskBoard.Shared.Api;

/// <summary>The paths of the server, used by the server, the client and the tests.</summary>
public static class ApiRoutes
{
    /// <summary>Everything under this path needs a signed-in user, except <see cref="SignIn"/>.</summary>
    public const string Api = "/api";

    public const string SignIn = Api + "/sign-in";
    public const string SignOut = Api + "/sign-out";
    public const string Session = Api + "/session";
    public const string Boards = Api + "/boards";

    public static string Board(Guid boardId) => $"{Boards}/{boardId}";

    public static string Members(Guid boardId) => $"{Board(boardId)}/members";

    public static string Member(Guid boardId, Guid userId) => $"{Members(boardId)}/{userId}";

    public static string Lists(Guid boardId) => $"{Board(boardId)}/lists";

    public static string List(Guid boardId, Guid listId) => $"{Lists(boardId)}/{listId}";

    public static string ListMove(Guid boardId, Guid listId) => $"{List(boardId, listId)}/move";

    public static string Cards(Guid boardId, Guid listId) => $"{List(boardId, listId)}/cards";

    public static string Card(Guid boardId, Guid cardId) => $"{Board(boardId)}/cards/{cardId}";

    public static string CardMove(Guid boardId, Guid cardId) => $"{Card(boardId, cardId)}/move";

    public static string CardRestore(Guid boardId, Guid cardId) => $"{Card(boardId, cardId)}/restore";

    public static string ArchivedCards(Guid boardId) => $"{Board(boardId)}/archived-cards";

    public static string Labels(Guid boardId) => $"{Board(boardId)}/labels";

    public static string Label(Guid boardId, Guid labelId) => $"{Labels(boardId)}/{labelId}";

    /// <summary>Gives the token that every change request carries. Open to all: signing in needs it too.</summary>
    public const string AntiforgeryToken = "/antiforgery-token";

    /// <summary>The request header that carries the anti-forgery token.</summary>
    public const string AntiforgeryHeader = "X-CSRF-TOKEN";
}
