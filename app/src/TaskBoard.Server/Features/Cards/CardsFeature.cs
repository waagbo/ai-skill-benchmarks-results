using TaskBoard.Contracts;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

public sealed class CardsFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.Cards, AddCard.HandleAsync);
        app.MapGet(ApiRoutes.Card, OpenCard.HandleAsync);
        app.MapPut(ApiRoutes.Card, SaveCard.HandleAsync);
        app.MapPost(ApiRoutes.CardMove, MoveCard.HandleAsync);
        app.MapPost(ApiRoutes.CardArchive, ArchiveCard.HandleAsync);
        app.MapPost(ApiRoutes.CardRestore, RestoreCard.HandleAsync);
        app.MapGet(ApiRoutes.ArchivedCards, ListArchivedCards.HandleAsync);
    }
}
