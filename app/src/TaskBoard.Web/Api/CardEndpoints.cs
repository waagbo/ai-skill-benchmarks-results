using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", CreateAsync);
        board.MapPut("/cards/{cardId:guid}", UpdateAsync);
        board.MapPost("/cards/{cardId:guid}/move", MoveAsync);
        board.MapDelete("/cards/{cardId:guid}", DeleteAsync);
    }

    private static async Task<IResult> CreateAsync(
        Guid boardId, Guid listId, CreateCardRequest request, AppDbContext db, HttpContext http)
    {
        if (!Input.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return Input.Invalid("A card title", Limits.CardTitle);
        }

        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
        {
            return ListEndpoints.NoSuchList();
        }

        var position = await db.Cards.CountAsync(c => c.ListId == listId);
        db.Cards.Add(new Card { ListId = listId, Title = title, Position = position });
        await db.SaveChangesAsync();
        return await BoardReader.ReadAsync(db, boardId, http);
    }

    private static async Task<IResult> UpdateAsync(
        Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db, HttpContext http)
    {
        if (!Input.TryClean(request.Title, Limits.CardTitle, out var title))
        {
            return Input.Invalid("A card title", Limits.CardTitle);
        }

        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > Limits.CardDescription || description.Contains('\0'))
        {
            return ApiResults.BadRequest($"A description can be at most {Limits.CardDescription} characters.");
        }

        if (request.LabelIds is null || request.AssigneeIds is null || request.Checklist is null)
        {
            return ApiResults.BadRequest("Labels, assignees and checklist are required.");
        }

        if (request.Checklist.Count > Limits.ChecklistItems)
        {
            return ApiResults.BadRequest($"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        var card = await db.Cards
            .AsSplitQuery()
            .Include(c => c.Labels)
            .Include(c => c.Checklist)
            .Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
        if (card is null)
        {
            return NoSuchCard();
        }

        if (card.Version != request.Version)
        {
            return ApiResults.Conflict(
                "Someone else changed this card while you had it open. Close it and open it again to see the latest version.");
        }

        var labelIds = request.LabelIds.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
        {
            return ApiResults.BadRequest("A chosen label is not on this board.");
        }

        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId)) != assigneeIds.Count)
        {
            return ApiResults.BadRequest("Only members of the board can be assigned.");
        }

        var checklist = new List<ChecklistItem>();
        foreach (var input in request.Checklist)
        {
            if (!Input.TryClean(input?.Text, Limits.ChecklistText, out var text))
            {
                return Input.Invalid("A checklist item", Limits.ChecklistText);
            }

            var item = card.Checklist.SingleOrDefault(i => i.Id == input!.Id && !checklist.Contains(i))
                ?? new ChecklistItem { CardId = card.Id, Text = text };
            item.Text = text;
            item.IsDone = input!.IsDone;
            item.Position = checklist.Count;
            checklist.Add(item);
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        card.Checklist.RemoveAll(item => !checklist.Contains(item));
        foreach (var item in checklist.Where(item => !card.Checklist.Contains(item)))
        {
            // Added through the context, so EF treats an item with an id as new.
            db.Add(item);
        }

        card.Labels.RemoveAll(label => !labelIds.Contains(label.LabelId));
        foreach (var (labelId, position) in labelIds.Select((id, i) => (id, i)))
        {
            var label = card.Labels.SingleOrDefault(l => l.LabelId == labelId);
            if (label is null)
            {
                card.Labels.Add(label = new CardLabel { CardId = card.Id, LabelId = labelId });
            }

            label.Position = position;
        }

        card.Assignees.RemoveAll(a => !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds
            .Where(id => card.Assignees.All(a => a.UserId != id))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id })
            .ToList());

        if (request.MoveToListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
            {
                return ListEndpoints.NoSuchList();
            }

            await PlaceAsync(db, card, listId, beforeCardId: null);
        }

        await db.SaveChangesAsync();
        return await BoardReader.ReadAsync(db, boardId, http);
    }

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db, HttpContext http)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
        if (card is null)
        {
            return NoSuchCard();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
        {
            return ListEndpoints.NoSuchList();
        }

        await PlaceAsync(db, card, request.ListId, request.BeforeCardId);
        await db.SaveChangesAsync();
        return await BoardReader.ReadAsync(db, boardId, http);
    }

    private static async Task<IResult> DeleteAsync(Guid boardId, Guid cardId, AppDbContext db, HttpContext http)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
        if (card is null)
        {
            return NoSuchCard();
        }

        var remaining = await OtherCardsAsync(db, card.ListId, card.Id);
        Ordering.Renumber(remaining);
        db.Cards.Remove(card);
        await db.SaveChangesAsync();
        return await BoardReader.ReadAsync(db, boardId, http);
    }

    /// <summary>Puts a card in front of another card of the target list, or at its end.</summary>
    private static async Task PlaceAsync(AppDbContext db, Card card, Guid listId, Guid? beforeCardId)
    {
        if (beforeCardId == card.Id)
        {
            return;
        }

        var target = await OtherCardsAsync(db, listId, card.Id);
        var index = target.FindIndex(c => c.Id == beforeCardId);
        target.Insert(index < 0 ? target.Count : index, card);

        if (card.ListId != listId)
        {
            Ordering.Renumber(await OtherCardsAsync(db, card.ListId, card.Id));
            card.ListId = listId;
        }

        Ordering.Renumber(target);
    }

    private static Task<List<Card>> OtherCardsAsync(AppDbContext db, Guid listId, Guid exceptCardId) =>
        db.Cards.Where(c => c.ListId == listId && c.Id != exceptCardId).OrderBy(c => c.Position).ToListAsync();

    private static IResult NoSuchCard() => ApiResults.NotFound("The board has no such card. It may have been removed.");
}
