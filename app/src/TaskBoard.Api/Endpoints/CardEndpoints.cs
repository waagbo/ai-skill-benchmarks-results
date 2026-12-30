using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Common;

namespace TaskBoard.Api.Endpoints;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this RouteGroupBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}").AddEndpointFilter(RequireMember);

        board.MapPost("/lists/{listId:guid}/cards", async (Guid listId, NameRequest request, BoardAccess access, BoardDbContext db) =>
        {
            if (Clean(request.Name, Limits.CardTitle) is not { } title) return Invalid($"Enter a title of at most {Limits.CardTitle} characters.");
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == access.BoardId)) return Results.NotFound();
            db.Cards.Add(new() { ListId = listId, Title = title, Position = await NextPosition(db, listId) });
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        board.MapPost("/cards/{cardId:guid}/move", async (Guid cardId, MoveCardRequest request, BoardAccess access, BoardDbContext db) =>
        {
            var card = await FindCard(db, access, cardId).SingleOrDefaultAsync(c => c.ArchivedAt == null);
            if (card is null) return Results.NotFound();
            if (await Move(db, access, card, request) is { } error) return error;
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        board.MapPut("/cards/{cardId:guid}", SaveCard);

        // "Remove card" archives. Nothing is deleted.
        board.MapPost("/cards/{cardId:guid}/archive", async (Guid cardId, BoardAccess access, BoardDbContext db) =>
        {
            var card = await FindCard(db, access, cardId).SingleOrDefaultAsync(c => c.ArchivedAt == null);
            if (card is null) return Results.NotFound();
            card.ArchivedAt = DateTimeOffset.UtcNow;
            card.Version++;
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        board.MapPost("/cards/{cardId:guid}/restore", async (Guid cardId, BoardAccess access, BoardDbContext db) =>
        {
            var card = await FindCard(db, access, cardId).SingleOrDefaultAsync(c => c.ArchivedAt != null);
            if (card is null) return Results.NotFound();
            card.ArchivedAt = null;
            card.Position = await NextPosition(db, card.ListId);
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        board.MapGet("/archived-cards", async (BoardAccess access, BoardDbContext db) => Results.Ok(await db.Cards
            .Where(c => c.List.BoardId == access.BoardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, c.List.Name, c.ArchivedAt!.Value))
            .ToListAsync()));
    }

    private static IQueryable<Card> FindCard(BoardDbContext db, BoardAccess access, Guid cardId) =>
        db.Cards.Where(c => c.Id == cardId && c.List.BoardId == access.BoardId);

    private static async Task<int> NextPosition(BoardDbContext db, Guid listId) =>
        (await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position) ?? -1) + 1;

    private static async Task<IResult?> Move(BoardDbContext db, BoardAccess access, Card card, MoveCardRequest request)
    {
        if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == access.BoardId))
            return Invalid("That list is not on this board.");
        if (request.BeforeCardId == card.Id) return null;

        var others = await db.Cards
            .Where(c => c.ListId == request.ListId && c.ArchivedAt == null && c.Id != card.Id)
            .OrderBy(c => c.Position).ToListAsync();
        var index = others.FindIndex(c => c.Id == request.BeforeCardId);
        others.Insert(index < 0 ? others.Count : index, card);
        card.ListId = request.ListId;
        for (var i = 0; i < others.Count; i++) others[i].Position = i;
        return null;
    }

    private static async Task<IResult> SaveCard(Guid cardId, SaveCardRequest request, BoardAccess access, BoardDbContext db)
    {
        var card = await FindCard(db, access, cardId)
            .Include(c => c.Checklist).Include(c => c.Labels).Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.ArchivedAt == null);
        if (card is null) return Results.NotFound();
        if (card.Version != request.Version)
            return Results.Problem("Someone else changed this card while you were editing it. Close it and open it again.",
                statusCode: StatusCodes.Status409Conflict);

        if (Clean(request.Title, Limits.CardTitle) is not { } title) return Invalid($"Enter a title of at most {Limits.CardTitle} characters.");
        var description = request.Description?.Trim() ?? "";
        if (description.Length > Limits.Description) return Invalid("The description is too long.");
        if (request.LabelIds is null || request.AssigneeIds is null || request.Checklist is null) return Invalid("Incomplete card.");
        if (request.Checklist.Count > Limits.ChecklistItems) return Invalid($"A checklist holds at most {Limits.ChecklistItems} items.");

        var labelIds = request.LabelIds.Distinct().ToList();
        var labels = await db.Labels.Where(l => l.BoardId == access.BoardId && labelIds.Contains(l.Id)).ToListAsync();
        if (labels.Count != labelIds.Count) return Invalid("That label is not on this board.");

        var assigneeIds = request.AssigneeIds.Distinct().ToList();
        var assignees = await db.BoardMembers.Where(m => m.BoardId == access.BoardId && assigneeIds.Contains(m.UserId))
            .Select(m => m.User).ToListAsync();
        if (assignees.Count != assigneeIds.Count) return Invalid("Only members of the board can be assigned.");

        var kept = new HashSet<ChecklistItem>();
        for (var i = 0; i < request.Checklist.Count; i++)
        {
            var sent = request.Checklist[i];
            if (sent is null || Clean(sent.Text, Limits.ChecklistText) is not { } text)
                return Invalid($"A checklist item needs a text of at most {Limits.ChecklistText} characters.");
            var item = card.Checklist.SingleOrDefault(x => x.Id == sent.Id && x.ArchivedAt == null);
            if (item is null)
            {
                item = new ChecklistItem { CardId = card.Id };
                db.ChecklistItems.Add(item);
            }
            (item.Text, item.Done, item.Position) = (text, sent.Done, i);
            kept.Add(item);
        }
        foreach (var item in card.Checklist.Where(x => x.ArchivedAt == null && !kept.Contains(x)))
            item.ArchivedAt = DateTimeOffset.UtcNow;

        (card.Title, card.Description, card.DueDate) = (title, description, request.DueDate);
        card.Labels.Clear();
        card.Labels.AddRange(labels);
        card.Assignees.Clear();
        card.Assignees.AddRange(assignees);
        card.Version++;
        if (request.Move is { } move && await Move(db, access, card, move) is { } error) return error;

        await db.SaveChangesAsync();
        return Results.Ok(await db.LoadBoardAsync(access));
    }
}
