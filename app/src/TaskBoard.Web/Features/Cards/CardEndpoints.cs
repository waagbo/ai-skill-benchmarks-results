namespace TaskBoard.Web.Features.Cards;

internal static class CardEndpoints
{
    public static void MapCards(this RouteGroupBuilder api)
    {
        api.MapPost("/lists/{listId:guid}/cards", AddCard.HandleAsync);
        api.MapGet("/cards/{cardId:guid}", GetCard.HandleAsync);
        api.MapPut("/cards/{cardId:guid}", SaveCard.HandleAsync);
        api.MapPost("/cards/{cardId:guid}/move", MoveCard.HandleAsync);
        api.MapPost("/cards/{cardId:guid}/archive", ArchiveCard.HandleAsync);
        api.MapPost("/cards/{cardId:guid}/restore", RestoreCard.HandleAsync);
        api.MapGet("/boards/{boardId:guid}/archived-cards", ListArchivedCards.HandleAsync);
    }
}
