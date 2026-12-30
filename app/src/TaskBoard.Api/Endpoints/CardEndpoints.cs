using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Validation;

namespace TaskBoard.Api.Endpoints;

public static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", AddCard);
        board.MapPut("/cards/{cardId:guid}", UpdateCard);
        board.MapPost("/cards/{cardId:guid}/move", MoveCard);
        board.MapDelete("/cards/{cardId:guid}", RemoveCard);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreCard);
    }

    private static IResult NoTitle() => Invalid($"A card needs a title of at most {Limits.CardTitle} characters.");

    private static IResult Changed() =>
        Results.Problem("Someone else changed this card in the meantime.", statusCode: StatusCodes.Status409Conflict);

    private static Task<Card?> FindCard(AppDbContext db, Guid boardId, Guid cardId, bool removed = false) =>
        db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId && (c.RemovedAt != null) == removed);

    /// <summary>The cards of a list that are on the board, in order.</summary>
    private static Task<List<Card>> CardsIn(AppDbContext db, Guid listId) =>
        db.Cards.Where(c => c.ListId == listId && c.RemovedAt == null).OrderBy(c => c.Position).ToListAsync();

    private static async Task MoveTo(AppDbContext db, Card card, Guid listId, int index)
    {
        var source = await CardsIn(db, card.ListId);
        var target = card.ListId == listId ? source : await CardsIn(db, listId);
        if (target != source)
        {
            source.Remove(card);
            Number(source, (c, position) => c.Position = position);
            card.ListId = listId;
        }

        Place(target, card, index, (c, position) => c.Position = position);
    }

    private static async Task<IResult> AddCard(Guid boardId, Guid listId, CardTitleRequest request, AppDbContext db)
    {
        if (Required(request.Title, Limits.CardTitle) is not { } title)
        {
            return NoTitle();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
        {
            return Results.NotFound();
        }

        var card = new Card
        {
            ListId = listId,
            Title = title,
            Position = await db.Cards.CountAsync(c => c.ListId == listId && c.RemovedAt == null),
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync();
        return Results.Ok(new CreatedDto(card.Id));
    }

    private static async Task<IResult> UpdateCard(Guid boardId, Guid cardId, UpdateCardRequest request, AppDbContext db)
    {
        if (await FindCard(db, boardId, cardId) is not { } card)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Changed();
        }

        if (Required(request.Title, Limits.CardTitle) is not { } title)
        {
            return NoTitle();
        }

        var description = request.Description ?? "";
        if (description.Length > Limits.Description)
        {
            return Invalid($"The description is longer than {Limits.Description} characters.");
        }

        var checklist = request.Checklist ?? [];
        var texts = checklist.Select(i => Required(i.Text, Limits.ChecklistText)).ToList();
        if (checklist.Count > Limits.ChecklistItems || texts.Contains(null))
        {
            return Invalid($"A checklist has at most {Limits.ChecklistItems} items of 1 to {Limits.ChecklistText} characters.");
        }

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
        {
            return Invalid("A label does not belong to this board.");
        }

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        if (await db.Members.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId)) != assigneeIds.Count)
        {
            return Invalid("Only members of the board can be assigned.");
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
        {
            return Invalid("The list does not belong to this board.");
        }

        await db.Entry(card).Collection(c => c.Labels).LoadAsync();
        await db.Entry(card).Collection(c => c.Assignees).LoadAsync();
        await db.Entry(card).Collection(c => c.Checklist).LoadAsync();

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;
        // Remove the old rows first, so that the new ones can reuse their keys.
        card.Labels.Clear();
        card.Assignees.Clear();
        card.Checklist.Clear();
        await db.SaveChangesAsync();

        card.Labels.AddRange(labelIds.Select((id, i) => new CardLabel { CardId = card.Id, LabelId = id, Position = i }));
        card.Assignees.AddRange(assigneeIds.Select(id => new CardAssignee { CardId = card.Id, UserId = id }));
        card.Checklist.AddRange(checklist.Select((item, i) => new ChecklistItem { CardId = card.Id, Text = texts[i]!, Done = item.Done, Position = i }));

        if (card.ListId != request.ListId)
        {
            await MoveTo(db, card, request.ListId, int.MaxValue);
        }

        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> MoveCard(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db)
    {
        if (await FindCard(db, boardId, cardId) is not { } card)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Changed();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
        {
            return Invalid("The list does not belong to this board.");
        }

        // A new place in the same list overwrites nothing that an open card dialog holds.
        if (card.ListId != request.ListId)
        {
            card.Version++;
        }

        await MoveTo(db, card, request.ListId, request.Index);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveCard(Guid boardId, Guid cardId, int version, AppDbContext db)
    {
        if (await FindCard(db, boardId, cardId) is not { } card)
        {
            return Results.NotFound();
        }

        if (card.Version != version)
        {
            return Changed();
        }

        var rest = await CardsIn(db, card.ListId);
        rest.Remove(card);
        Number(rest, (c, position) => c.Position = position);
        card.RemovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RestoreCard(Guid boardId, Guid cardId, AppDbContext db)
    {
        if (await FindCard(db, boardId, cardId, removed: true) is not { } card)
        {
            return Results.NotFound();
        }

        var cards = await CardsIn(db, card.ListId);
        card.RemovedAt = null;
        Place(cards, card, card.Position, (c, position) => c.Position = position);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
