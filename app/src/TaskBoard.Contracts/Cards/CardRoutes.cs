namespace TaskBoard.Contracts;

public static partial class ApiRoutes
{
    /// <summary>The cards of a board: POST adds one. Clients use <see cref="CardsOfBoard"/>.</summary>
    public const string Cards = Boards + "/{boardId:guid}/cards";

    /// <summary>One card: GET opens it, PUT saves it. Clients use <see cref="CardById"/>.</summary>
    public const string Card = Cards + "/{cardId:guid}";

    /// <summary>POST puts a card in another place. Clients use <see cref="CardMoveById"/>.</summary>
    public const string CardMove = Card + "/move";

    /// <summary>POST archives a card. Clients use <see cref="CardArchiveById"/>.</summary>
    public const string CardArchive = Card + "/archive";

    /// <summary>POST brings an archived card back. Clients use <see cref="CardRestoreById"/>.</summary>
    public const string CardRestore = Card + "/restore";

    /// <summary>GET lists a board's archived cards. Clients use <see cref="ArchivedCardsOf"/>.</summary>
    public const string ArchivedCards = Boards + "/{boardId:guid}/archived-cards";

    public static string CardsOfBoard(Guid boardId) => $"{BoardById(boardId)}/cards";

    public static string CardById(Guid boardId, Guid cardId) => $"{CardsOfBoard(boardId)}/{cardId}";

    public static string CardMoveById(Guid boardId, Guid cardId) => $"{CardById(boardId, cardId)}/move";

    public static string CardArchiveById(Guid boardId, Guid cardId) => $"{CardById(boardId, cardId)}/archive";

    public static string CardRestoreById(Guid boardId, Guid cardId) => $"{CardById(boardId, cardId)}/restore";

    public static string ArchivedCardsOf(Guid boardId) => $"{BoardById(boardId)}/archived-cards";
}
