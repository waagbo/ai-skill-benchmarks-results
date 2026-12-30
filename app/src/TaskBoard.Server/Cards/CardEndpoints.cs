using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Cards;

public static class CardEndpoints
{
    public static void MapCards(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", Create);
        board.MapGet("/cards/{cardId:guid}", Get);
        board.MapPut("/cards/{cardId:guid}", Update);
        board.MapPost("/cards/{cardId:guid}/move", Move);
        board.MapDelete("/cards/{cardId:guid}", Archive);
        board.MapGet("/archived-cards", ListArchived);
        board.MapPost("/cards/{cardId:guid}/restore", Restore);
    }

    /// <summary>The cards of one board. Every lookup starts here, so no id can reach into another board.</summary>
    private static IQueryable<Card> CardsOf(AppDbContext db, Guid boardId) =>
        db.Cards.Where(c => c.List.BoardId == boardId);

    private static IQueryable<Card> ActiveCardsIn(AppDbContext db, Guid listId) =>
        db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null);

    private static async Task<IResult> Create(
        Guid boardId, Guid listId, CreateCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, ct))
        {
            return Results.NotFound();
        }

        var title = Api.Required(request.Title, Limits.CardTitle, "The title", out var error);
        if (error is not null)
        {
            return error;
        }

        var card = new Card { ListId = listId, Title = title, Position = await ActiveCardsIn(db, listId).CountAsync(ct) };
        db.Cards.Add(card);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new CardSummaryDto(card.Id, card.Title, card.Description, null, [], [], 0, 0));
    }

    private static async Task<IResult> Get(Guid boardId, Guid cardId, AppDbContext db, CancellationToken ct)
    {
        var card = await CardsOf(db, boardId)
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        var members = await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync(ct);

        return Results.Ok(new CardDetailDto(
            card.Id,
            card.ListId,
            card.Title,
            card.Description,
            card.DueDate,
            card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToList(),
            card.Assignees.Select(a => a.UserId).Where(members.Contains).ToList(),
            card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Id, i.Text, i.IsDone)).ToList(),
            card.Version));
    }

    private static async Task<IResult> Update(
        Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var card = await CardsOf(db, boardId)
            .Where(c => c.Id == cardId && c.ArchivedAt == null)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .SingleOrDefaultAsync(ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Api.Conflict("Someone else changed this card. Close it and open it again.");
        }

        // Check everything before changing anything.
        var title = Api.Required(request.Title, Limits.CardTitle, "The title", out var error);
        if (error is not null)
        {
            return error;
        }

        if (request.Description.Length > Limits.Description)
        {
            return Api.Invalid($"The description can be at most {Limits.Description} characters.");
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Count)
        {
            return Api.Invalid("A label does not belong to this board.");
        }

        var members = await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync(ct);
        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        // Someone already assigned is accepted even if they have since been removed from the board:
        // a dialog opened before the removal still sends them, and must be able to save.
        if (assigneeIds.Except(members).Except(card.Assignees.Select(a => a.UserId)).Any())
        {
            return Api.Invalid("Only members of the board can be assigned.");
        }

        if (ChecklistError(card, request.Checklist) is { } checklistError)
        {
            return checklistError;
        }

        if (request.MoveToListId is { } targetListId && targetListId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == targetListId && l.BoardId == boardId, ct))
            {
                return Api.Invalid("The list does not belong to this board.");
            }

            await MoveToList(db, card, targetListId, int.MaxValue, ct);
        }

        card.Title = title;
        card.Description = request.Description;
        card.DueDate = request.DueDate;
        card.Version++;

        SetLabels(card, labelIds);
        SetAssignees(card, assigneeIds, members);
        SetChecklist(db, card, request.Checklist, time.GetUtcNow());

        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static IResult? ChecklistError(Card card, IReadOnlyList<ChecklistItemDto> items)
    {
        if (items.Count > Limits.ChecklistItems)
        {
            return Api.Invalid($"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        // The JSON reader checks nulls in properties, but not inside arrays.
        if (items.Any(item => item is null))
        {
            return Api.Invalid("A checklist item is empty.");
        }

        foreach (var item in items)
        {
            Api.Required(item.Text, Limits.ChecklistText, "The text of a checklist item", out var error);
            if (error is not null)
            {
                return error;
            }
        }

        var existing = items.Where(i => i.Id is not null).Select(i => i.Id!.Value).ToList();
        return existing.Distinct().Count() != existing.Count || existing.Except(card.Checklist.Select(i => i.Id)).Any()
            ? Api.Invalid("A checklist item does not belong to this card.")
            : null;
    }

    private static void SetLabels(Card card, List<Guid> labelIds)
    {
        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        for (var position = 0; position < labelIds.Count; position++)
        {
            var existing = card.Labels.SingleOrDefault(l => l.LabelId == labelIds[position]);
            if (existing is null)
            {
                card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = labelIds[position], Position = position });
            }
            else
            {
                existing.Position = position;
            }
        }
    }

    private static void SetAssignees(Card card, List<Guid> assigneeIds, List<Guid> members)
    {
        // Rows of removed members stay, so their assignments return if they are added again.
        card.Assignees.RemoveAll(a => members.Contains(a.UserId) && !assigneeIds.Contains(a.UserId));
        foreach (var userId in assigneeIds.Where(id => card.Assignees.All(a => a.UserId != id)))
        {
            card.Assignees.Add(new CardAssignee { CardId = card.Id, UserId = userId });
        }
    }

    private static void SetChecklist(
        AppDbContext db, Card card, IReadOnlyList<ChecklistItemDto> items, DateTimeOffset now)
    {
        var existing = card.Checklist.ToDictionary(i => i.Id);
        for (var position = 0; position < items.Count; position++)
        {
            var wanted = items[position];
            if (wanted.Id is { } id)
            {
                var item = existing[id];
                item.Text = wanted.Text.Trim();
                item.IsDone = wanted.IsDone;
                item.Position = position;
                existing.Remove(id);
            }
            else
            {
                db.ChecklistItems.Add(new ChecklistItem
                {
                    CardId = card.Id,
                    Text = wanted.Text.Trim(),
                    IsDone = wanted.IsDone,
                    Position = position,
                });
            }
        }

        foreach (var removed in existing.Values)
        {
            removed.RemovedAt = now;
        }
    }

    private static async Task<IResult> Move(
        Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt == null, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
        {
            return Api.Invalid("The list does not belong to this board.");
        }

        var position = int.MaxValue;
        if (request.OnCardId is { } onCardId)
        {
            var target = await ActiveCardsIn(db, request.ListId).Where(c => c.Id == onCardId)
                .Select(c => (int?)c.Position).SingleOrDefaultAsync(ct);
            if (target is null)
            {
                return Api.Conflict("The board has changed. Try the move again.");
            }

            position = target.Value;
        }

        await MoveToList(db, card, request.ListId, position, ct);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task MoveToList(AppDbContext db, Card card, Guid listId, int position, CancellationToken ct)
    {
        if (card.ListId != listId)
        {
            var left = await ActiveCardsIn(db, card.ListId).Where(c => c.Id != card.Id).ToListAsync(ct);
            Positions.Compact(left);
        }

        var siblings = await ActiveCardsIn(db, listId).ToListAsync(ct);
        card.ListId = listId;
        Positions.Place(siblings, card, position);
    }

    private static async Task<IResult> Archive(
        Guid boardId, Guid cardId, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt == null, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        var remaining = await ActiveCardsIn(db, card.ListId).Where(c => c.Id != card.Id).ToListAsync(ct);
        Positions.Compact(remaining);
        card.ArchivedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ListArchived(Guid boardId, AppDbContext db, CancellationToken ct)
    {
        var cards = await CardsOf(db, boardId)
            .Where(c => c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, c.List.Name, c.ArchivedAt!.Value))
            .ToListAsync(ct);
        return Results.Ok(cards);
    }

    private static async Task<IResult> Restore(Guid boardId, Guid cardId, AppDbContext db, CancellationToken ct)
    {
        var card = await CardsOf(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId && c.ArchivedAt != null, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        var siblings = await ActiveCardsIn(db, card.ListId).ToListAsync(ct);
        card.ArchivedAt = null;
        Positions.Place(siblings, card, card.Position);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
