using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Cards;

public static class CardEndpoints
{
    public static void MapCards(this RouteGroupBuilder api)
    {
        api.MapPost("/lists/{listId:guid}/cards", AddAsync);
        api.MapPost("/cards/{cardId:guid}/move", MoveAsync);
        api.MapGet("/cards/{cardId:guid}", GetAsync);
        api.MapPut("/cards/{cardId:guid}", SaveAsync);
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> AddAsync(
        Guid listId, AddCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Title, Limits.Name) is not { } title)
            return Validation.Problem(nameof(request.Title), "Enter a title of at most 200 characters.");

        var boardId = await access.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        if (!await access.Lists.AnyAsync(l => l.Id == listId, ct))
            return TypedResults.NotFound();

        var last = await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position, ct);
        db.Cards.Add(new Card { ListId = listId, Title = title, Position = (last ?? -1) + 1 });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CardDto>, NotFound>> GetAsync(Guid cardId, BoardAccess access, CancellationToken ct)
    {
        var card = await access.Cards
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .WithContents()
            .AsNoTracking()
            .SingleOrDefaultAsync(ct);

        return card is null ? TypedResults.NotFound() : TypedResults.Ok(card.ToDto());
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem, ProblemHttpResult>> SaveAsync(
        Guid cardId, SaveCardRequest request, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var errors = CardValidation.Check(request);
        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        var boardId = await access.BoardOfCardAsync(cardId, ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var card = await access.Cards.Where(c => c.Id == cardId).WithContents().SingleOrDefaultAsync(ct);
        if (card is null)
            return TypedResults.NotFound();
        if (CardConflicts.Check(card.Version, request.Version, card.ArchivedAt is not null) is { } refusal)
            return refusal;

        var itemIds = request.Checklist.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToList();
        if (itemIds.Distinct().Count() != itemIds.Count || itemIds.Except(card.Checklist.Select(i => i.Id)).Any())
            return Validation.Problem(nameof(request.Checklist), "The checklist has an item that is not on this card.");

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Count)
            return Validation.Problem(nameof(request.LabelIds), "One of the labels is not on this board.");

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        var assignees = await db.BoardMembers
            .Where(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId))
            .Select(m => m.User)
            .ToListAsync(ct);
        if (assignees.Count != assigneeIds.Count)
            return Validation.Problem(nameof(request.AssigneeIds), "Only members of the board can be assigned.");

        if (request.ListId != card.ListId)
        {
            if (!await access.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
                return CardConflicts.ListGone();
            await CardPlacement.PlaceAsync(db, card, request.ListId, int.MaxValue, ct);
        }

        card.Title = request.Title.Trim();
        card.Description = CardValidation.NormalizeLines(request.Description);
        card.DueDate = request.DueDate;
        SaveChecklist(card, request.Checklist, time.GetUtcNow());
        SaveLabels(card, labelIds);
        card.Assignees.RemoveAll(user => !assigneeIds.Contains(user.Id));
        card.Assignees.AddRange(assignees.Except(card.Assignees));
        card.Version++;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static void SaveLabels(Card card, List<Guid> labelIds)
    {
        card.Labels.RemoveAll(label => !labelIds.Contains(label.LabelId));
        foreach (var (labelId, position) in labelIds.Select((id, position) => (id, position)))
        {
            if (card.Labels.SingleOrDefault(l => l.LabelId == labelId) is { } label)
                label.Position = position;
            else
                card.Labels.Add(new CardLabel { LabelId = labelId, Position = position });
        }
    }

    private static void SaveChecklist(Card card, List<ChecklistItemDraft> drafts, DateTimeOffset now)
    {
        var existing = card.Checklist.ToDictionary(i => i.Id);
        foreach (var (draft, position) in drafts.Select((draft, position) => (draft, position)))
        {
            if (draft.Id is { } id && existing.Remove(id, out var item))
                (item.Text, item.Done, item.Position) = (draft.Text.Trim(), draft.Done, position);
            else
                card.Checklist.Add(new ChecklistItem { Text = draft.Text.Trim(), Done = draft.Done, Position = position });
        }

        // What is left was taken off the list: hide it.
        foreach (var item in existing.Values)
            item.RemovedAt = now;
    }

    /// <summary>A card with its labels, assignees and the checklist items that have not been removed.</summary>
    private static IQueryable<Card> WithContents(this IQueryable<Card> cards) => cards
        .Include(c => c.Labels)
        .Include(c => c.Assignees)
        .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
        .AsSplitQuery();

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> MoveAsync(
        Guid cardId, MoveCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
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
        if (!await access.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
            return CardConflicts.ListGone();

        await CardPlacement.PlaceAsync(db, card, request.ListId, request.Index, ct);
        card.Version++;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
