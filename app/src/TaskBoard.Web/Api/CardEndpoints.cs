using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;
using static TaskBoard.Web.Api.ApiSetup;

namespace TaskBoard.Web.Api;

public static class CardEndpoints
{
    public static void MapCards(this IEndpointRouteBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");

        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, CreateCardRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                if (!TryClean(request.Title, Limits.Title, out var title))
                    return Invalid($"Enter a title of at most {Limits.Title} characters.");
                if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                    return Results.NotFound();
                var count = await db.Cards.CountAsync(c => c.ListId == listId);
                db.Cards.Add(new Card { ListId = listId, Title = title, Position = count });
                return Results.NoContent();
            }));

        board.MapPost("/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
                if (card is null || !await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
                    return Results.NotFound();
                await MoveAsync(db, card, request.ListId, request.BeforeCardId);
                return Results.NoContent();
            }));

        board.MapPut("/cards/{cardId:guid}", (Guid boardId, Guid cardId, SaveCardRequest request, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), _ => SaveAsync(db, boardId, cardId, request)));

        // "Removing" a card archives it.
        board.MapPost("/cards/{cardId:guid}/archive", (Guid boardId, Guid cardId, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
                if (card is null)
                    return Results.NotFound();
                Renumber(await db.Cards.Where(c => c.ListId == card.ListId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync());
                card.ArchivedAt = DateTime.UtcNow;
                card.Version++;
                return Results.NoContent();
            }));

        board.MapPost("/cards/{cardId:guid}/restore", (Guid boardId, Guid cardId, ClaimsPrincipal user, BoardDbContext db) =>
            db.ChangeBoardAsync(boardId, user.Id(), async _ =>
            {
                var card = await db.Cards.IgnoreQueryFilters()
                    .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId && c.ArchivedAt != null);
                if (card is null)
                    return Results.NotFound();
                // Back to the end of the list it was archived from.
                card.Position = await db.Cards.CountAsync(c => c.ListId == card.ListId);
                card.ArchivedAt = null;
                card.Version++;
                return Results.NoContent();
            }));

        board.MapGet("/archive", async (Guid boardId, ClaimsPrincipal user, BoardDbContext db) =>
        {
            if (await db.FindBoardAsync(boardId, user.Id()) is null)
                return Results.NotFound();
            var cards = await db.Cards.IgnoreQueryFilters().AsNoTracking()
                .Where(c => c.List.BoardId == boardId && c.ArchivedAt != null)
                .OrderByDescending(c => c.ArchivedAt)
                .Include(c => c.List).Include(c => c.Labels)
                .ToListAsync();
            return Results.Ok(cards.Select(c => new ArchivedCardDto(c.Id, c.Title, c.Description, c.List.Name, c.ArchivedAt!.Value,
                [.. c.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color))])));
        });
    }

    private static async Task<IResult> SaveAsync(BoardDbContext db, Guid boardId, Guid cardId, SaveCardRequest request)
    {
        if (!TryClean(request.Title, Limits.Title, out var title))
            return Invalid($"Enter a title of at most {Limits.Title} characters.");
        var description = (request.Description ?? "").ReplaceLineEndings("\n");
        if (description.Length > Limits.Description)
            return Invalid($"The description can be at most {Limits.Description} characters.");
        var items = request.Checklist ?? [];
        if (items.Count > Limits.ChecklistItems)
            return Invalid($"A checklist can have at most {Limits.ChecklistItems} items.");
        if (items.Any(i => !TryClean(i.Text, Limits.ChecklistText, out _)))
            return Invalid($"Checklist items need a text of at most {Limits.ChecklistText} characters.");

        var card = await db.Cards.IgnoreQueryFilters().AsSplitQuery()
            .Include(c => c.Labels).Include(c => c.Assignees).Include(c => c.Checklist)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
        if (card is null)
            return Results.NotFound();
        if (card.ArchivedAt is not null)
            return Conflict("Someone else removed this card. It is in the archive.");
        // Refuse to overwrite what someone else did since this user read the card: an edit, or a move
        // that the requested move would undo.
        if (card.Version != request.Version)
            return Conflict("Someone else changed this card.");
        if (request.ListId is { } wanted && card.ListId != wanted && card.ListId != request.FromListId)
            return Conflict("Someone else moved this card.");

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        var labels = await db.Labels.Where(l => l.BoardId == boardId && labelIds.Contains(l.Id)).ToListAsync();
        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        var memberCount = await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId));
        if (labels.Count != labelIds.Count || memberCount != assigneeIds.Count)
            return Conflict("A label or member is no longer available on this board.");

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        card.Labels.RemoveAll(l => !labelIds.Contains(l.Id));
        card.Labels.AddRange(labels.Where(l => card.Labels.All(x => x.Id != l.Id)));

        // Only current members can be unchecked; assignments of removed members are kept.
        var members = await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync();
        card.Assignees.RemoveAll(a => members.Contains(a.UserId) && !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds.Where(id => card.Assignees.All(a => a.UserId != id))
            .Select(id => new CardAssignee { CardId = card.Id, UserId = id }));

        var existing = card.Checklist.ToDictionary(i => i.Id);
        foreach (var removed in card.Checklist.Where(i => i.ArchivedAt == null && items.All(x => x.Id != i.Id)))
            removed.ArchivedAt = DateTime.UtcNow;
        foreach (var (item, position) in items.Select((item, position) => (item, position)))
        {
            if (!existing.TryGetValue(item.Id, out var entity) || entity.ArchivedAt is not null)
            {
                // Never trust a client-chosen id: it could belong to another card.
                entity = new ChecklistItem { Id = Guid.CreateVersion7(), CardId = card.Id, Text = "" };
                db.ChecklistItems.Add(entity);
            }
            entity.Text = item.Text.Trim();
            entity.Done = item.Done;
            entity.Position = position;
        }

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                return Invalid("That list is no longer on this board.");
            await MoveAsync(db, card, listId, beforeCardId: null);
        }
        return Results.NoContent();
    }

    private static IResult Conflict(string message) => Results.Conflict(new ErrorDto(message));

    private static async Task MoveAsync(BoardDbContext db, Card card, Guid listId, Guid? beforeCardId)
    {
        if (beforeCardId == card.Id)
            return;
        if (card.ListId != listId)
        {
            Renumber(await db.Cards.Where(c => c.ListId == card.ListId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync());
            card.ListId = listId;
        }
        var target = await db.Cards.Where(c => c.ListId == listId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync();
        var index = target.FindIndex(c => c.Id == beforeCardId);
        target.Insert(index < 0 ? target.Count : index, card);
        Renumber(target);
    }

    private static void Renumber(List<Card> cards)
    {
        for (var i = 0; i < cards.Count; i++)
            cards[i].Position = i;
    }
}
