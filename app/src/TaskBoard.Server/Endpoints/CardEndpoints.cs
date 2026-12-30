using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

internal static class CardEndpoints
{
    public static void MapCardEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", CreateCardAsync);
        board.MapGet("/cards/{cardId:guid}", GetCardAsync);
        board.MapPut("/cards/{cardId:guid}", SaveCardAsync);
        board.MapPut("/cards/{cardId:guid}/position", MoveCardAsync);
        board.MapDelete("/cards/{cardId:guid}", ArchiveCardAsync);
        board.MapGet("/archived-cards", ListArchivedCardsAsync);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreCardAsync);
    }

    private static async Task<IResult> CreateCardAsync(
        Guid boardId,
        Guid listId,
        CreateCardRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        if (!await ListIsOnBoardAsync(db, boardId, listId, cancellationToken))
        {
            return TypedResults.NotFound();
        }

        var card = new Card
        {
            BoardId = boardId,
            ListId = listId,
            Title = request.Title.Trim(),
            Position = await EndOfListAsync(db, listId, cancellationToken),
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created(
            $"/api/boards/{boardId}/cards/{card.Id}",
            new CardSummary(card.Id, card.Title, card.Description, card.DueDate, [], [], 0, 0));
    }

    private static async Task<IResult> GetCardAsync(
        Guid boardId,
        Guid cardId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var card = await FindDetailsAsync(db, boardId, cardId, cancellationToken);
        return card is null ? TypedResults.NotFound() : TypedResults.Ok(card);
    }

    private static async Task<IResult> SaveCardAsync(
        Guid boardId,
        Guid cardId,
        SaveCardRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var card = await db.Cards
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.BoardId == boardId && c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (card.ArchivedAt is not null)
        {
            return CardRemoved();
        }

        // Also checked by the database when the save is written: Version is a concurrency token.
        if (card.Version != request.Version)
        {
            return CardChanged();
        }

        // Check everything before changing anything.
        if (!await ListIsOnBoardAsync(db, boardId, request.ListId, cancellationToken))
        {
            return Problems.Invalid("listId", "The board has no such list.");
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        var labels = await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), cancellationToken);
        if (labels != labelIds.Count)
        {
            return Problems.Invalid("labelIds", "The board has no such label.");
        }

        var memberIds = (await db.BoardMembers
                .Where(m => m.BoardId == boardId && m.RemovedAt == null)
                .Select(m => m.UserId)
                .ToListAsync(cancellationToken))
            .ToHashSet();
        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        // Someone who was removed from the board while the dialog was open can still be in the request.
        // That is fine if they were on the card, but they cannot be put on it.
        if (assigneeIds.Any(id => !memberIds.Contains(id) && card.Assignees.All(a => a.UserId != id)))
        {
            return Problems.Invalid("assigneeIds", "Only members of the board can be assigned.");
        }

        var existingItems = card.Checklist.ToDictionary(i => i.Id);
        var sentItemIds = request.Checklist.Where(i => i?.Id is not null).Select(i => i.Id!.Value).ToList();
        if (request.Checklist.Any(i => i is null)
            || sentItemIds.Distinct().Count() != sentItemIds.Count
            || !sentItemIds.All(existingItems.ContainsKey))
        {
            return Problems.Invalid("checklist", "The card has no such item, or an item is there twice.");
        }

        card.Title = request.Title.Trim();
        card.Description = request.Description;
        card.DueDate = request.DueDate;

        if (card.ListId != request.ListId)
        {
            card.Position = await EndOfListAsync(db, request.ListId, cancellationToken);
            card.ListId = request.ListId;
        }

        SetLabels(card, labelIds);
        SetAssignees(card, assigneeIds, memberIds);
        SetChecklist(card, request.Checklist, existingItems);

        // A save that changes nothing leaves the version, so that it gets in nobody's way.
        if (db.ChangeTracker.HasChanges())
        {
            card.Version++;
        }

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(await FindDetailsAsync(db, boardId, cardId, cancellationToken));
    }

    private static async Task<IResult> MoveCardAsync(
        Guid boardId,
        Guid cardId,
        MoveCardRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.BoardId == boardId && c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (card.ArchivedAt is not null)
        {
            return CardRemoved();
        }

        if (card.ListId != request.FromListId)
        {
            return CardChanged();
        }

        if (!await ListIsOnBoardAsync(db, boardId, request.ListId, cancellationToken))
        {
            return Problems.Invalid("listId", "The board has no such list.");
        }

        // In front of itself: it stays where it is.
        if (request.BeforeCardId == cardId && request.ListId == card.ListId)
        {
            return TypedResults.NoContent();
        }

        var cards = await db.Cards
            .Where(c => c.ListId == request.ListId && c.ArchivedAt == null && c.Id != cardId)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellationToken);
        var index = request.BeforeCardId is null ? cards.Count : cards.FindIndex(c => c.Id == request.BeforeCardId);
        if (index < 0)
        {
            return Problems.Conflict("Board changed", "Someone else moved cards in this list. Reload the board.");
        }

        if (card.ListId != request.ListId)
        {
            card.ListId = request.ListId;
            card.Version++;
        }

        cards.Insert(index, card);
        for (var position = 0; position < cards.Count; position++)
        {
            cards[position].Position = position;
        }

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> ArchiveCardAsync(
        Guid boardId,
        Guid cardId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.BoardId == boardId && c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (card.ArchivedAt is null)
        {
            card.ArchivedAt = DateTimeOffset.UtcNow;
            // So that a save that is under way at the same time is refused.
            card.Version++;
            await db.SaveChangesAsync(cancellationToken);
        }

        return TypedResults.NoContent();
    }

    private static async Task<IResult> ListArchivedCardsAsync(
        Guid boardId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var cards = await db.Cards
            .Where(c => c.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCard(c.Id, c.Title, c.List.Name, c.ArchivedAt!.Value))
            .ToListAsync(cancellationToken);

        return TypedResults.Ok(cards);
    }

    private static async Task<IResult> RestoreCardAsync(
        Guid boardId,
        Guid cardId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.BoardId == boardId && c.Id == cardId, cancellationToken);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (card.ArchivedAt is not null)
        {
            // Back to the list that it was in, at the end.
            card.Position = await EndOfListAsync(db, card.ListId, cancellationToken);
            card.ArchivedAt = null;
            await db.SaveChangesAsync(cancellationToken);
        }

        return TypedResults.NoContent();
    }

    private static Task<CardDetails?> FindDetailsAsync(
        TaskBoardDbContext db,
        Guid boardId,
        Guid cardId,
        CancellationToken cancellationToken) =>
        db.Cards
            .Where(c => c.BoardId == boardId && c.Id == cardId)
            .Select(c => new CardDetails(
                c.Id,
                c.ListId,
                c.Title,
                c.Description,
                c.DueDate,
                c.Labels.OrderBy(cl => cl.Position).Select(cl => cl.LabelId).ToList(),
                c.Assignees
                    .Where(a => a.Member.RemovedAt == null)
                    .OrderBy(a => a.Member.User.DisplayName)
                    .Select(a => a.UserId)
                    .ToList(),
                c.Checklist
                    .Where(i => i.RemovedAt == null)
                    .OrderBy(i => i.Position).ThenBy(i => i.Id)
                    .Select(i => new ChecklistItemInfo(i.Id, i.Text, i.IsDone))
                    .ToList(),
                c.ArchivedAt,
                c.Version))
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

    private static void SetLabels(Card card, List<Guid> labelIds)
    {
        card.Labels.RemoveAll(link => !labelIds.Contains(link.LabelId));
        for (var position = 0; position < labelIds.Count; position++)
        {
            var link = card.Labels.Find(l => l.LabelId == labelIds[position]);
            if (link is null)
            {
                card.Labels.Add(new CardLabel { LabelId = labelIds[position], Position = position });
            }
            else
            {
                link.Position = position;
            }
        }
    }

    // The rows of removed members stay: those people are not shown, so the request cannot speak for them.
    private static void SetAssignees(Card card, List<Guid> assigneeIds, HashSet<Guid> memberIds)
    {
        card.Assignees.RemoveAll(a => memberIds.Contains(a.UserId) && !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds
            .Where(id => memberIds.Contains(id) && card.Assignees.All(a => a.UserId != id))
            .Select(id => new CardAssignee { UserId = id })
            .ToList());
    }

    private static void SetChecklist(
        Card card,
        IReadOnlyList<ChecklistItemEdit> edits,
        Dictionary<Guid, ChecklistItem> existingItems)
    {
        var kept = edits.Select(e => e.Id).ToHashSet();
        foreach (var item in existingItems.Values.Where(i => !kept.Contains(i.Id)))
        {
            item.RemovedAt = DateTimeOffset.UtcNow;
        }

        for (var position = 0; position < edits.Count; position++)
        {
            var edit = edits[position];
            if (edit.Id is { } id)
            {
                var item = existingItems[id];
                item.Text = edit.Text.Trim();
                item.IsDone = edit.IsDone;
                item.Position = position;
            }
            else
            {
                card.Checklist.Add(new ChecklistItem { Text = edit.Text.Trim(), IsDone = edit.IsDone, Position = position });
            }
        }
    }

    private static Task<bool> ListIsOnBoardAsync(
        TaskBoardDbContext db,
        Guid boardId,
        Guid listId,
        CancellationToken cancellationToken) =>
        db.Lists.AnyAsync(l => l.BoardId == boardId && l.Id == listId, cancellationToken);

    // After the archived cards too, so that a restored card does not come back in the middle.
    private static async Task<int> EndOfListAsync(TaskBoardDbContext db, Guid listId, CancellationToken cancellationToken)
    {
        var last = await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position, cancellationToken);
        return (last ?? -1) + 1;
    }

    private static IResult CardChanged() => Problems.Conflict(
        "Card changed",
        "Someone else changed this card after you opened it. Reload to see their changes.");

    private static IResult CardRemoved() => Problems.Conflict(
        "Card removed",
        "Someone removed this card from the board. Reload to see the board as it is now.");
}
