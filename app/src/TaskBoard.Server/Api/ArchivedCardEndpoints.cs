using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

/// <summary>"Remove card" archives a Card. The Archived cards of a Board are listed and restored here.</summary>
public sealed class ArchivedCardEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var board = api.MapBoard();
        board.MapPost("/cards/{cardId:guid}/archive", ArchiveCard);
        board.MapGet("/archived-cards", ListArchivedCards);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreCard);
    }

    private static async Task<IResult> ArchiveCard(
        Guid boardId, Guid cardId, ArchiveCardRequest request, AppDbContext db)
    {
        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await db.CardsOf(boardId).SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
            return Results.NotFound();
        if (card.Version != request.Version)
            return Refuse.CardOutOfDate();

        card.ArchivedAt = DateTimeOffset.UtcNow;
        card.Version++;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    private static async Task<IResult> RestoreCard(Guid boardId, Guid cardId, AppDbContext db)
    {
        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await db.ArchivedCardsOf(boardId).SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
            return Results.NotFound();

        var list = await db.Lists.SingleAsync(l => l.Id == card.ListId);
        if (list.RemovedAt is not null)
        {
            list.Position = ListPlacement.Last(await db.ListsOf(boardId).Select(l => l.Position).ToListAsync());
            list.RemovedAt = null;
        }
        card.Position = await db.BottomOfAsync(card.ListId);
        card.ArchivedAt = null;
        card.Version++;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }

    private static async Task<IResult> ListArchivedCards(Guid boardId, AppDbContext db) =>
        Results.Ok(await db.ArchivedCardsOf(boardId)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, db.Lists.Single(l => l.Id == c.ListId).Name))
            .ToListAsync());
}
