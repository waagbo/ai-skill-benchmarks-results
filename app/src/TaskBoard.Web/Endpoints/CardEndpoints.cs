using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class CardEndpoints
{
    public static void MapCards(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", CreateCard);
        board.MapGet("/cards/{cardId:guid}", GetCard);
        board.MapPut("/cards/{cardId:guid}", UpdateCard);
        board.MapPost("/cards/{cardId:guid}/move", MoveCard);
        board.MapDelete("/cards/{cardId:guid}", DeleteCard);
    }

    private static async Task<IResult> CreateCard(
        Guid boardId, Guid listId, CreateCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Api.TryText(request.Title, Limits.CardTitle, out var title))
        {
            return Api.TextRequired("A card title", Limits.CardTitle);
        }

        await using var transaction = await db.LockBoardAsync(boardId, ct);
        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, ct))
        {
            return Results.NotFound();
        }

        var position = await db.Cards.CountAsync(c => c.ListId == listId, ct);
        var card = new Card { ListId = listId, Title = title, Position = position };
        db.Cards.Add(card);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Results.Created((string?)null, new CreatedDto(card.Id));
    }

    private static async Task<IResult> GetCard(Guid boardId, Guid cardId, AppDbContext db, CancellationToken ct)
    {
        var card = await CardsOfBoard(db, boardId).AsNoTracking().SingleOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        return Results.Ok(new CardDto(
            card.Id,
            card.ListId,
            card.Title,
            card.Description,
            card.DueDate,
            card.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
            card.Assignees.Select(a => a.UserId).ToList(),
            card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.Done)).ToList(),
            card.Version));
    }

    private static async Task<IResult> UpdateCard(
        Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Api.TryText(request.Title, Limits.CardTitle, out var title))
        {
            return Api.TextRequired("A card title", Limits.CardTitle);
        }

        var description = request.Description.ReplaceLineEndings("\n").Trim();
        if (description.Length > Limits.Description)
        {
            return Api.Invalid($"A description can be at most {Limits.Description} characters.");
        }

        if (request.Checklist.Count > Limits.ChecklistItems)
        {
            return Api.Invalid($"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        var checklist = new List<ChecklistItem>();
        foreach (var item in request.Checklist)
        {
            if (!Api.TryText(item?.Text, Limits.ChecklistText, out var text))
            {
                return Api.TextRequired("The text of a checklist item", Limits.ChecklistText);
            }

            checklist.Add(new ChecklistItem { CardId = cardId, Text = text, Done = item!.Done, Position = checklist.Count });
        }

        await using var transaction = await db.LockBoardAsync(boardId, ct);

        var card = await CardsOfBoard(db, boardId).SingleOrDefaultAsync(c => c.Id == cardId, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Api.Conflict("Someone else changed this card. Close it and open it again to see their changes.");
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), ct) != labelIds.Count)
        {
            return Api.Invalid("One of the labels does not belong to this board.");
        }

        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), ct)
            != assigneeIds.Count)
        {
            return Api.Invalid("Only members of the board can be assigned. Close the card and open it again.");
        }

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, ct))
            {
                return Api.Invalid("That list does not belong to this board.");
            }

            await CardOrdering.PlaceAsync(db, card, listId, beforeCardId: null, ct);
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        card.Checklist.Clear();
        db.AddRange(checklist);

        SetLabels(card, labelIds);
        SetAssignees(card, assigneeIds);

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Results.NoContent();
    }

    private static async Task<IResult> MoveCard(
        Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockBoardAsync(boardId, ct);

        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List!.BoardId == boardId, ct);
        if (card is null || !await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
        {
            return Results.NotFound();
        }

        await CardOrdering.PlaceAsync(db, card, request.ListId, request.BeforeCardId, ct);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Results.NoContent();
    }

    private static async Task<IResult> DeleteCard(Guid boardId, Guid cardId, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await db.LockBoardAsync(boardId, ct);

        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List!.BoardId == boardId, ct);
        if (card is null)
        {
            return Results.NotFound();
        }

        await CardOrdering.CloseGapAsync(db, card, ct);
        db.Cards.Remove(card);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return Results.NoContent();
    }

    private static IQueryable<Card> CardsOfBoard(AppDbContext db, Guid boardId) =>
        db.Cards
            .Include(c => c.Checklist)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .AsSplitQuery()
            .Where(c => c.List!.BoardId == boardId);

    private static void SetLabels(Card card, List<Guid> labelIds)
    {
        card.Labels.RemoveAll(x => !labelIds.Contains(x.LabelId));
        for (var position = 0; position < labelIds.Count; position++)
        {
            var existing = card.Labels.Find(x => x.LabelId == labelIds[position]);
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

    private static void SetAssignees(Card card, List<Guid> userIds)
    {
        card.Assignees.RemoveAll(a => !userIds.Contains(a.UserId));
        foreach (var userId in userIds.Where(id => card.Assignees.TrueForAll(a => a.UserId != id)))
        {
            card.Assignees.Add(new CardAssignee { CardId = card.Id, UserId = userId });
        }
    }
}
