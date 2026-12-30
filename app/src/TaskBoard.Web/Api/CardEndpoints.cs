using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class CardEndpoints
{
    private const string CardGone = "That card is no longer on this board.";

    public static void MapCardEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", CreateCard);
        board.MapGet("/cards/{cardId:guid}", GetCard);
        board.MapPut("/cards/{cardId:guid}", UpdateCard);
        board.MapPut("/cards/{cardId:guid}/position", MoveCard);
        board.MapDelete("/cards/{cardId:guid}", RemoveCard);
    }

    private static async Task<IResult> CreateCard(Guid boardId, Guid listId, CreateCardRequest request,
        AppDbContext db, CancellationToken cancellation)
    {
        if (!Problems.TryText(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, cancellation))
        {
            return Problems.NotFound("That list is not on this board.");
        }

        db.Cards.Add(new Card { ListId = listId, Title = title, Position = await EndOf(db, listId, cancellation) });
        await db.SaveChangesAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> GetCard(Guid boardId, Guid cardId, AppDbContext db,
        CancellationToken cancellation)
    {
        var card = await FindCard(db.Cards.AsNoTracking(), boardId, cardId, cancellation);
        if (card is null)
        {
            return Problems.NotFound(CardGone);
        }

        return Results.Ok(new CardDto(
            card.Id,
            card.ListId,
            card.Title,
            card.Description,
            card.DueDate,
            card.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToList(),
            card.Assignees.Select(a => a.UserId).ToList(),
            card.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.Done)).ToList(),
            card.Version));
    }

    private static async Task<IResult> UpdateCard(Guid boardId, Guid cardId, UpdateCardRequest request,
        AppDbContext db, CancellationToken cancellation)
    {
        var card = await FindCard(db.Cards, boardId, cardId, cancellation);
        if (card is null)
        {
            return Problems.NotFound(CardGone);
        }

        if (card.Version != request.Version)
        {
            return Problems.Conflict("Somebody else changed this card. Close it and open it again to see their changes.");
        }

        if (!Problems.TryText(request.Title, Limits.CardTitle, out var title))
        {
            return InvalidTitle();
        }

        if (request.Description.Length > Limits.Description)
        {
            return Problems.Invalid($"A description can be at most {Limits.Description} characters.");
        }

        if (request.Checklist.Count > Limits.ChecklistItems)
        {
            return Problems.Invalid($"A checklist can have at most {Limits.ChecklistItems} items.");
        }

        var checklist = new List<ChecklistItem>();
        foreach (var item in request.Checklist)
        {
            // The JSON reader does not reject a null inside an array.
            if (item is null || !Problems.TryText(item.Text, Limits.ChecklistText, out var text))
            {
                return Problems.Invalid($"A checklist item needs a text of at most {Limits.ChecklistText} characters.");
            }

            checklist.Add(new ChecklistItem { CardId = card.Id, Text = text, Done = item.Done, Position = checklist.Count });
        }

        // Labels and assignees must belong to this board, whatever ids the request names.
        var labelIds = request.LabelIds.Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id), cancellation) != labelIds.Count)
        {
            return Problems.Invalid("A label on this card is not a label of the board.");
        }

        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId), cancellation)
            != assigneeIds.Count)
        {
            return Problems.Invalid("Only members of the board can be assigned to a card.");
        }

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId, cancellation))
            {
                return Problems.Invalid("That list is not on this board.");
            }

            card.Position = await EndOf(db, listId, cancellation);
            card.ListId = listId;
        }

        card.Title = title;
        card.Description = request.Description;
        card.DueDate = request.DueDate;
        card.Version++;

        db.RemoveRange(card.Checklist);
        db.AddRange(checklist);

        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        for (var i = 0; i < labelIds.Count; i++)
        {
            var existing = card.Labels.SingleOrDefault(l => l.LabelId == labelIds[i]);
            if (existing is null)
            {
                card.Labels.Add(new CardLabel { CardId = card.Id, LabelId = labelIds[i], Position = i });
            }
            else
            {
                existing.Position = i;
            }
        }

        card.Assignees.RemoveAll(a => !assigneeIds.Contains(a.UserId));
        foreach (var userId in assigneeIds.Where(id => card.Assignees.All(a => a.UserId != id)))
        {
            card.Assignees.Add(new CardAssignee { CardId = card.Id, UserId = userId });
        }

        await db.SaveChangesAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveCard(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db,
        CancellationToken cancellation)
    {
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, cancellation);
        if (card is null)
        {
            return Problems.NotFound(CardGone);
        }

        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, cancellation))
        {
            return Problems.NotFound("That list is not on this board.");
        }

        if (request.BeforeCardId == cardId)
        {
            return Results.NoContent();
        }

        var target = await db.Cards.Where(c => c.ListId == request.ListId && c.Id != cardId)
            .OrderBy(c => c.Position).ThenBy(c => c.Id)
            .ToListAsync(cancellation);
        var before = target.SingleOrDefault(c => c.Id == request.BeforeCardId);
        if (request.BeforeCardId is not null && before is null)
        {
            return Problems.Conflict("The list changed while you moved the card. Try again.");
        }

        card.ListId = request.ListId;
        Ordering.PlaceBefore(target, card, before);
        for (var i = 0; i < target.Count; i++)
        {
            target[i].Position = i;
        }

        await db.SaveChangesAsync(cancellation);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveCard(Guid boardId, Guid cardId, HttpContext http, AppDbContext db,
        ILoggerFactory loggers, CancellationToken cancellation)
    {
        var removed = await db.Cards.Where(c => c.Id == cardId && c.List.BoardId == boardId)
            .ExecuteDeleteAsync(cancellation);
        if (removed == 0)
        {
            return Problems.NotFound(CardGone);
        }

        loggers.CreateLogger("TaskBoard.Web.Cards").LogInformation(
            "User {UserId} removed card {CardId} from board {BoardId}", http.User.UserId(), cardId, boardId);
        return Results.NoContent();
    }

    private static Task<Card?> FindCard(IQueryable<Card> cards, Guid boardId, Guid cardId,
        CancellationToken cancellation) =>
        cards.Include(c => c.Checklist)
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .AsSplitQuery()
            .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId, cancellation);

    private static async Task<int> EndOf(AppDbContext db, Guid listId, CancellationToken cancellation) =>
        (await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position, cancellation) ?? -1) + 1;

    private static IResult InvalidTitle() =>
        Problems.Invalid($"A card needs a title of at most {Limits.CardTitle} characters.");
}
