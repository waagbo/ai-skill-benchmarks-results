using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class CardEndpoints
{
    /// <param name="board">The <c>/boards/{boardId}</c> group, which already checks membership.</param>
    public static void MapCards(this RouteGroupBuilder board)
    {
        // Every query below is restricted to the board in the address, never to the card id alone.
        board.MapPost("/lists/{listId:guid}/cards", CreateAsync);
        board.MapPut("/cards/{cardId:guid}", UpdateAsync);
        board.MapPost("/cards/{cardId:guid}/move", MoveAsync);
        board.MapDelete("/cards/{cardId:guid}", RemoveAsync);
    }

    private static async Task<IResult> CreateAsync(
        Guid boardId, Guid listId, CreateCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Validation.Required(request.Title, Limits.CardTitle, "Title", out var title, out var error))
        {
            return error;
        }

        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, ct))
        {
            return TypedResults.NotFound();
        }

        var position = await db.Cards.CountAsync(c => c.ListId == listId, ct);
        db.Cards.Add(new Card { Id = Guid.CreateVersion7(), ListId = listId, Title = title, Position = position });

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> UpdateAsync(
        Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Validation.Required(request.Title, Limits.CardTitle, "Title", out var title, out var error))
        {
            return error;
        }

        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > Limits.CardDescription)
        {
            return Validation.Problem("Description", $"Description can be at most {Limits.CardDescription} characters.");
        }

        var checklist = request.Checklist ?? [];
        if (checklist.Count > Limits.ChecklistItems)
        {
            return Validation.Problem("Checklist", $"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        var texts = new List<string>(checklist.Count);
        foreach (var item in checklist)
        {
            if (!Validation.Required(item?.Text, Limits.ChecklistItemText, "Checklist item", out var text, out error))
            {
                return error;
            }

            texts.Add(text);
        }

        var card = await db.Cards
            .AsSplitQuery()
            .Include(c => c.Checklist)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, ct);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (card.Version != request.Version)
        {
            return TypedResults.Problem(
                "Someone else changed this card after you opened it. Close it and open it again to see their changes.",
                statusCode: 409);
        }

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Count)
        {
            return Validation.Problem("Labels", "A label does not belong to this board.");
        }

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), ct) != assigneeIds.Count)
        {
            return Validation.Problem("Assignees", "Only members of the board can be assigned.");
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        ApplyLabels(card, labelIds);
        ApplyAssignees(card, assigneeIds);
        ApplyChecklist(db, card, checklist, texts);

        if (request.MoveToListId is { } targetListId && targetListId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == targetListId && l.BoardId == boardId, ct))
            {
                return Validation.Problem("List", "That list does not exist any more.");
            }

            await PlaceCardAsync(db, card, targetListId, beforeCardId: null, ct);
        }

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, ct);
        if (card is null || !await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
        {
            return TypedResults.NotFound();
        }

        await PlaceCardAsync(db, card, request.ListId, request.BeforeCardId, ct);

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, Guid cardId, AppDbContext db, CancellationToken ct)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, ct);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        var remaining = await CardsInListAsync(db, card.ListId, except: card.Id, ct);
        Renumber(remaining);
        db.Cards.Remove(card);

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    /// <summary>Puts a card into a list and renumbers the cards of the lists involved.</summary>
    private static async Task PlaceCardAsync(
        AppDbContext db, Card card, Guid targetListId, Guid? beforeCardId, CancellationToken ct)
    {
        if (beforeCardId == card.Id)
        {
            return;
        }

        if (card.ListId != targetListId)
        {
            Renumber(await CardsInListAsync(db, card.ListId, except: card.Id, ct));
        }

        var target = await CardsInListAsync(db, targetListId, except: card.Id, ct);

        // If the card to insert before has meanwhile gone elsewhere, append instead.
        var index = beforeCardId is { } before ? target.FindIndex(c => c.Id == before) : -1;
        target.Insert(index < 0 ? target.Count : index, card);

        card.ListId = targetListId;
        Renumber(target);
    }

    private static Task<List<Card>> CardsInListAsync(AppDbContext db, Guid listId, Guid except, CancellationToken ct) =>
        db.Cards.Where(c => c.ListId == listId && c.Id != except).OrderBy(c => c.Position).ToListAsync(ct);

    private static void Renumber(List<Card> cards)
    {
        for (var i = 0; i < cards.Count; i++)
        {
            cards[i].Position = i;
        }
    }

    private static void ApplyLabels(Card card, List<Guid> labelIds)
    {
        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        for (var i = 0; i < labelIds.Count; i++)
        {
            var label = card.Labels.Find(l => l.LabelId == labelIds[i]);
            if (label is null)
            {
                label = new CardLabel { CardId = card.Id, LabelId = labelIds[i] };
                card.Labels.Add(label);
            }

            label.Position = i;
        }
    }

    private static void ApplyAssignees(Card card, List<Guid> userIds)
    {
        card.Assignees.RemoveAll(a => !userIds.Contains(a.UserId));
        for (var i = 0; i < userIds.Count; i++)
        {
            var assignee = card.Assignees.Find(a => a.UserId == userIds[i]);
            if (assignee is null)
            {
                assignee = new CardAssignee { CardId = card.Id, UserId = userIds[i] };
                card.Assignees.Add(assignee);
            }

            assignee.Position = i;
        }
    }

    private static void ApplyChecklist(
        AppDbContext db, Card card, IReadOnlyList<ChecklistItemDto> requested, List<string> texts)
    {
        var unused = card.Checklist.ToDictionary(i => i.Id);

        for (var i = 0; i < requested.Count; i++)
        {
            // Ids sent for new items are placeholders from the client; the server assigns its own.
            if (!unused.Remove(requested[i].Id, out var item))
            {
                item = new ChecklistItem { Id = Guid.CreateVersion7(), CardId = card.Id };
                db.ChecklistItems.Add(item);
            }

            item.Text = texts[i];
            item.IsDone = requested[i].IsDone;
            item.Position = i;
        }

        db.ChecklistItems.RemoveRange(unused.Values);
    }
}
