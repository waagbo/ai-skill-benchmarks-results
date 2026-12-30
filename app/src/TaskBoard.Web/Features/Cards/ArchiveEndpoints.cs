using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Removing a card from a board archives it; nothing is deleted.</summary>
internal static class ArchiveEndpoints
{
    public static void MapArchive(this IEndpointRouteBuilder api)
    {
        api.MapGet("/boards/{boardId:guid}/archived-cards", ListAsync);
        api.MapPost("/cards/{cardId:guid}/archive", ArchiveAsync);
        api.MapPost("/cards/{cardId:guid}/restore", RestoreAsync);
    }

    private static async Task<Results<Ok<List<ArchivedCardDto>>, NotFound>> ListAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken cancellationToken)
    {
        if (!await db.Boards.VisibleTo(user.Id()).AnyAsync(b => b.Id == boardId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var cards = await db.Cards
            .Include(c => c.List)
            .Include(c => c.Labels)
            .Where(c => c.List.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(cards
            .Select(c => new ArchivedCardDto(
                c.Id,
                c.Title,
                [.. c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId)],
                c.List.Name,
                c.Version))
            .ToList());
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ArchiveAsync(
        Guid cardId, CardVersionRequest request, ClaimsPrincipal user, BoardDbContext db, TimeProvider time,
        CancellationToken cancellationToken)
    {
        if (await db.LockBoardOfCardAsync(cardId, user.Id(), cancellationToken) is not var (boardLock, _))
        {
            return TypedResults.NotFound();
        }

        await using var board = boardLock;
        var card = await db.Cards.SingleAsync(c => c.Id == cardId, cancellationToken);
        if (CardRules.IsStale(card, request.Version))
        {
            return Problems.Conflict(CardEndpoints.Stale);
        }

        var remaining = await db.CardsInListAsync(card.ListId, cancellationToken);
        remaining.Remove(card);
        Ordering.Renumber(remaining);
        card.ArchivedAt = time.GetUtcNow();
        card.Version++;
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<RestoreOutcome>, NotFound, ProblemHttpResult>> RestoreAsync(
        Guid cardId, CardVersionRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        if (await db.LockBoardOfCardAsync(cardId, user.Id(), cancellationToken) is not var (boardLock, boardId))
        {
            return TypedResults.NotFound();
        }

        await using var board = boardLock;
        var card = await db.Cards.Include(c => c.List).SingleAsync(c => c.Id == cardId, cancellationToken);
        if (RestoreRules.IsStale(card, request.Version))
        {
            return Problems.Conflict(CardEndpoints.Stale);
        }

        var lists = await db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null)
            .OrderBy(l => l.Position).ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);
        if (RestoreRules.Target(card.List, lists) is not { } target)
        {
            return Problems.Invalid("This board has no lists. Add a list first, then restore the card.");
        }

        var formerListRemoved = target.Id != card.ListId;
        var cards = await db.CardsInListAsync(target.Id, cancellationToken);
        card.ListId = target.Id;
        card.List = target;
        card.ArchivedAt = null;
        Ordering.Place(cards, card, null);
        card.Version++;
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.Ok(new RestoreOutcome(target.Name, formerListRemoved));
    }
}
