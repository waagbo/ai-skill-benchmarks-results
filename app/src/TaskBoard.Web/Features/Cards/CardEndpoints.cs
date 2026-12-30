using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Cards;

internal static class CardEndpoints
{
    /// <summary>Said whenever a change starts from a card that is no longer as it was.</summary>
    public const string Stale = "Someone has changed or removed this card since you loaded it. Nothing was saved.";

    public static void MapCards(this IEndpointRouteBuilder api)
    {
        api.MapPost("/lists/{listId:guid}/cards", AddAsync);
        api.MapPut("/cards/{cardId:guid}", UpdateAsync);
        api.MapPost("/cards/{cardId:guid}/move", MoveAsync);
    }

    private static async Task<Results<Created<CardDto>, NotFound, ProblemHttpResult>> AddAsync(
        Guid listId, AddCardRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        var boardId = await db.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId)
            .SingleOrDefaultAsync(cancellationToken);
        if (boardId is null)
        {
            return TypedResults.NotFound();
        }

        await using var board = await db.LockBoardAsync(boardId.Value, user.Id(), cancellationToken);
        if (board is null || !await db.Lists.AnyAsync(l => l.Id == listId && l.RemovedAt == null, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Clean(request.Title, Limits.CardTitle) is not { } title)
        {
            return InvalidTitle();
        }

        var cards = await db.CardsInListAsync(listId, cancellationToken);
        var card = new Card { ListId = listId, Title = title };
        Ordering.Place(cards, card, null);
        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.Created($"/api/cards/{card.Id}", card.ToDto());
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> UpdateAsync(
        Guid cardId, UpdateCardRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        if (await db.LockBoardOfCardAsync(cardId, user.Id(), cancellationToken) is not var (boardLock, boardId))
        {
            return TypedResults.NotFound();
        }

        await using var board = boardLock;
        var card = await db.Cards
            .Include(c => c.Checklist)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .SingleAsync(c => c.Id == cardId, cancellationToken);
        if (CardRules.IsStale(card, request.Version))
        {
            return Problems.Conflict(Stale);
        }

        if (TextRules.Clean(request.Title, Limits.CardTitle) is not { } title)
        {
            return InvalidTitle();
        }

        var description = request.Description;
        if (description.Length > Limits.CardDescription || !TextRules.CanBeStored(description))
        {
            return Problems.Invalid($"A description has at most {Limits.CardDescription:N0} characters.");
        }

        if (!await db.Lists.AnyAsync(
            l => l.Id == request.ListId && l.BoardId == boardId && l.RemovedAt == null, cancellationToken))
        {
            return Problems.Invalid("That list is no longer on this board.");
        }

        if (ChecklistRules.Apply(card, request.Checklist) is { } checklistError)
        {
            return Problems.Invalid(checklistError);
        }

        var boardLabels = await db.Labels.Where(l => l.BoardId == boardId).Select(l => l.Id)
            .ToListAsync(cancellationToken);
        var members = await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId)
            .ToListAsync(cancellationToken);
        if (CardLinkRules.Apply(card, request.LabelIds, request.AssigneeIds, boardLabels, members)
            is { } linkError)
        {
            return Problems.Invalid(linkError);
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        if (card.ListId != request.ListId)
        {
            await MoveToAsync(db, card, request.ListId, before: null, cancellationToken);
        }

        // A save that changes nothing must not make everyone else's copy stale.
        db.ChangeTracker.DetectChanges();
        if (db.ChangeTracker.HasChanges())
        {
            card.Version++;
        }

        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> MoveAsync(
        Guid cardId, MoveCardRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        if (await db.LockBoardOfCardAsync(cardId, user.Id(), cancellationToken) is not var (boardLock, boardId))
        {
            return TypedResults.NotFound();
        }

        await using var board = boardLock;
        var card = await db.Cards.SingleAsync(c => c.Id == cardId, cancellationToken);
        if (CardRules.IsStale(card, request.Version))
        {
            return Problems.Conflict(Stale);
        }

        if (!await db.Lists.AnyAsync(
            l => l.Id == request.ListId && l.BoardId == boardId && l.RemovedAt == null, cancellationToken))
        {
            return Problems.Invalid("That list is no longer on this board.");
        }

        // Putting it somewhere else than where it was dropped would go unnoticed, so say so instead.
        if (request.BeforeCardId is { } before && !await db.Cards.AnyAsync(
            c => c.Id == before && c.ListId == request.ListId && c.ArchivedAt == null, cancellationToken))
        {
            return Problems.Conflict(
                "The card you dropped it in front of has been moved or removed. Nothing was saved.");
        }

        await MoveToAsync(db, card, request.ListId, request.BeforeCardId, cancellationToken);
        db.ChangeTracker.DetectChanges();
        if (db.Entry(card).State == EntityState.Modified)
        {
            card.Version++;
        }

        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    /// <param name="before">The card to put this one in front of, or null for last.</param>
    private static async Task MoveToAsync(
        BoardDbContext db, Card card, Guid listId, Guid? before, CancellationToken cancellationToken)
    {
        var target = await db.CardsInListAsync(listId, cancellationToken);
        if (card.ListId != listId)
        {
            var source = await db.CardsInListAsync(card.ListId, cancellationToken);
            source.Remove(card);
            Ordering.Renumber(source);
            card.ListId = listId;
        }

        Ordering.Place(target, card, target.SingleOrDefault(c => c.Id == before));
    }

    private static ProblemHttpResult InvalidTitle() =>
        Problems.Invalid($"A card title has 1 to {Limits.CardTitle} characters.");
}
