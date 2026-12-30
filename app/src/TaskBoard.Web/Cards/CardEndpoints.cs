namespace TaskBoard.Web.Cards;

internal static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.MapPost("/lists/{listId:guid}/cards", AddCard.HandleAsync);
        board.MapGet("/cards/{cardId:guid}", GetCard.HandleAsync);
        board.MapPut("/cards/{cardId:guid}", UpdateCard.HandleAsync);
        board.MapPost("/cards/{cardId:guid}/move", MoveCard.HandleAsync);
        board.MapPost("/cards/{cardId:guid}/archive", ArchiveCard.HandleAsync);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreCard.HandleAsync);
        board.MapGet("/archived-cards", ArchivedCards.HandleAsync);
    }
}
