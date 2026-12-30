using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Cards;

/// <summary>"Remove card" archives it. Nothing is deleted.</summary>
public static class ArchiveEndpoints
{
    public static void MapArchive(this RouteGroupBuilder api)
    {
        api.MapPost("/cards/{cardId:guid}/archive", ArchiveAsync);
        api.MapPost("/cards/{cardId:guid}/restore", RestoreAsync);
        api.MapGet("/boards/{boardId:guid}/archived", ListAsync);
    }

    private static async Task<Results<Ok<ArchivedCardDto[]>, NotFound>> ListAsync(
        Guid boardId, BoardAccess access, CancellationToken ct)
    {
        if (!await access.Boards.AnyAsync(b => b.Id == boardId, ct))
            return TypedResults.NotFound();

        var cards = await access.Cards
            .Where(c => c.List.BoardId == boardId && c.ArchivedAt != null)
            .Include(c => c.List)
            .Include(c => c.Labels)
            .OrderByDescending(c => c.ArchivedAt)
            .AsNoTracking()
            .ToListAsync(ct);

        return TypedResults.Ok(cards
            .Select(c => new ArchivedCardDto(
                c.Id,
                c.Title,
                [.. c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
                c.DueDate,
                c.ListId,
                c.List.Name,
                c.List.RemovedAt is not null,
                c.ArchivedAt!.Value,
                c.Version))
            .ToArray());
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ArchiveAsync(
        Guid cardId, ArchiveCardRequest request, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var boardId = await access.BoardOfCardAsync(cardId, ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var card = await access.Cards.SingleOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
            return TypedResults.NotFound();
        if (CardConflicts.Check(card.Version, request.Version, card.ArchivedAt is not null) is { } refusal)
            return refusal;

        card.ArchivedAt = time.GetUtcNow();
        card.Version++;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RestoreAsync(
        Guid cardId, RestoreCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        var boardId = await access.BoardOfCardAsync(cardId, ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var card = await access.Cards.SingleOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
            return TypedResults.NotFound();
        if (CardConflicts.CheckRestore(card.Version, request.Version, card.ArchivedAt is not null) is { } refusal)
            return refusal;
        if (!await access.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
            return CardConflicts.ListGone();

        await CardPlacement.PlaceAsync(db, card, request.ListId, int.MaxValue, ct);
        card.ArchivedAt = null;
        card.Version++;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
