using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using static TaskBoard.Server.Endpoints.EndpointHelpers;

namespace TaskBoard.Server.Endpoints;

public static class CardEndpoints
{
    public static void MapCards(this RouteGroupBuilder api)
    {
        api.MapPost("/lists/{listId:guid}/cards", async (Guid listId, CreateCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var list = await db.Lists.FindAsync(listId);
            if (list is null || await db.MembershipAsync(list.BoardId, principal) is null)
            {
                return Results.NotFound();
            }

            if (Clean(request.Title, Limits.CardTitle) is not { } title)
            {
                return InvalidName("A card title", Limits.CardTitle);
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.LockBoardAsync(list.BoardId);
            var last = await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position) ?? -1;
            db.Cards.Add(new Card { ListId = listId, Title = title, Position = last + 1 });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        });

        var cards = api.MapGroup("/cards/{cardId:guid}");

        cards.MapGet("/", async (Guid cardId, ClaimsPrincipal principal, AppDbContext db) =>
            await FindCardAsync(db, cardId, principal) is { } card ? Results.Ok(card.ToDto()) : Results.NotFound());

        cards.MapPut("/", UpdateAsync);

        cards.MapPost("/move", async (Guid cardId, MoveCardRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (await BoardIdOfCardAsync(db, cardId, principal) is not { } boardId)
            {
                return Results.NotFound();
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.LockBoardAsync(boardId);
            var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId);
            if (card is null)
            {
                return Results.NotFound();
            }

            if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
            {
                return Invalid("The list is not on this board.");
            }

            await PlaceAsync(db, card, request.ListId, request.BeforeCardId);
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        });

        cards.MapDelete("/", async (Guid cardId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (await FindCardAsync(db, cardId, principal) is null)
            {
                return Results.NotFound();
            }

            await db.Cards.Where(c => c.Id == cardId).ExecuteDeleteAsync();
            return Results.NoContent();
        });
    }

    private static async Task<IResult> UpdateAsync(Guid cardId, UpdateCardRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (await BoardIdOfCardAsync(db, cardId, principal) is not { } boardId)
        {
            return Results.NotFound();
        }

        if (Clean(request.Title, Limits.CardTitle) is not { } title)
        {
            return InvalidName("A card title", Limits.CardTitle);
        }

        var description = request.Description ?? "";
        if (description.Length > Limits.Description)
        {
            return Invalid($"A description can have at most {Limits.Description} characters.");
        }

        var checklist = request.Checklist ?? [];
        if (checklist.Count > Limits.ChecklistItems || checklist.Any(i => Clean(i?.Text, Limits.ChecklistText) is null))
        {
            return Invalid($"A checklist can have {Limits.ChecklistItems} items of 1 to {Limits.ChecklistText} characters.");
        }

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
        {
            return Invalid("A label is not on this board.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockBoardAsync(boardId);

        // Checked under the lock, so that a member who is being removed cannot be assigned.
        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        if (await db.BoardMembers.CountAsync(m => m.BoardId == boardId && assigneeIds.Contains(m.UserId)) != assigneeIds.Count)
        {
            return Invalid("Only members of the board can be assigned.");
        }

        var card = await db.Cards
            .Include(c => c.Labels)
            .Include(c => c.Assignees)
            .Include(c => c.Checklist)
            .SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (card.Version != request.Version)
        {
            return Results.Problem("Someone else changed this card. Close it and open it again to see their changes.",
                statusCode: StatusCodes.Status409Conflict);
        }

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
            {
                return Invalid("The list is not on this board.");
            }

            await PlaceAsync(db, card, listId, beforeCardId: null);
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Version++;

        // The links are replaced as a whole: remove first, so that the same keys can be added again.
        card.Labels.Clear();
        card.Assignees.Clear();
        card.Checklist.Clear();
        await db.SaveChangesAsync();

        card.Labels.AddRange(labelIds.Select((id, i) => new CardLabel { CardId = cardId, LabelId = id, Position = i }));
        card.Assignees.AddRange(assigneeIds.Select(id => new CardAssignee { CardId = cardId, UserId = id }));
        card.Checklist.AddRange(checklist.Select((item, i) => new ChecklistItem { Text = item.Text.Trim(), Done = item.Done, Position = i }));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    /// <summary>Moves a card and renumbers the target list. The caller holds the board lock.</summary>
    private static async Task PlaceAsync(AppDbContext db, Card card, Guid listId, Guid? beforeCardId)
    {
        if (beforeCardId == card.Id)
        {
            return;
        }

        var target = await db.Cards.Where(c => c.ListId == listId && c.Id != card.Id).OrderBy(c => c.Position).ToListAsync();
        var index = target.FindIndex(c => c.Id == beforeCardId);
        target.Insert(index < 0 ? target.Count : index, card);
        card.ListId = listId;
        for (var i = 0; i < target.Count; i++)
        {
            target[i].Position = i;
        }
    }

    private static async Task<Guid?> BoardIdOfCardAsync(AppDbContext db, Guid cardId, ClaimsPrincipal principal)
    {
        var userId = principal.UserId();
        return await db.Cards
            .Where(c => c.Id == cardId && db.BoardMembers.Any(m => m.BoardId == c.List.BoardId && m.UserId == userId))
            .Select(c => (Guid?)c.List.BoardId)
            .SingleOrDefaultAsync();
    }

    private static async Task<Card?> FindCardAsync(AppDbContext db, Guid cardId, ClaimsPrincipal principal) =>
        await BoardIdOfCardAsync(db, cardId, principal) is null
            ? null
            : await db.Cards
                .Include(c => c.Labels)
                .Include(c => c.Assignees)
                .Include(c => c.Checklist)
                .AsSplitQuery()
                .AsNoTracking()
                .SingleOrDefaultAsync(c => c.Id == cardId);
}
