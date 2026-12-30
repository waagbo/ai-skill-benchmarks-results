using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

/// <summary>"Remove card" archives: the card leaves the board and can be restored.</summary>
public static class ArchiveEndpoints
{
    /// <param name="board">The group behind the membership check.</param>
    public static void MapArchive(this RouteGroupBuilder board)
    {
        board.MapGet("/archive", ListAsync);
        board.MapPost("/cards/{cardId:guid}/archive", ArchiveAsync);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreAsync);
    }

    private static async Task<IResult> ListAsync(Guid boardId, AppDbContext db, CancellationToken ct)
    {
        var cards = await db.Cards.AsNoTracking()
            .Where(c => c.List.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Include(c => c.List)
            .WithDetails()
            .ToListAsync(ct);

        return Results.Ok(cards.Select(c =>
            new ArchivedCardDto(c.ToDto(), c.List.Name, c.List.RemovedAt is not null, c.ArchivedAt!.Value)));
    }

    private static async Task<IResult> ArchiveAsync(
        Guid boardId, Guid cardId, ArchiveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await db.FindCardAsync(boardId, cardId, ct);
        if (card is null)
            return Results.NotFound();
        if (card.Version != request.Version || card.ArchivedAt is not null)
            return Refuse.Conflict(CardPlacement.ChangedMessage);

        var others = await db.CardsInAsync(card.ListId, ct);
        others.Remove(card);
        CardPlacement.Renumber(others);
        card.ArchivedAt = DateTimeOffset.UtcNow;
        card.Version++;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreAsync(
        Guid boardId, Guid cardId, RestoreCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await db.FindCardAsync(boardId, cardId, ct);
        if (card is null)
            return Results.NotFound();
        if (card.Version != request.Version || card.ArchivedAt is null)
            return Refuse.Conflict(CardPlacement.ChangedMessage);

        var listId = card.ListId;
        if (!await db.HasListAsync(boardId, listId, ct))
        {
            if (request.ListId is not { } chosen || !await db.HasListAsync(boardId, chosen, ct))
                return Refuse.Invalid("Choose a list for the card.");
            listId = chosen;
        }

        var cards = await db.CardsInAsync(listId, ct);
        card.ListId = listId;
        card.Position = cards.Count;
        card.ArchivedAt = null;
        card.Version++;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
