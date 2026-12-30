using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public sealed class CardEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var board = api.MapBoard();
        board.MapPost("/lists/{listId:guid}/cards", AddCard);
        board.MapGet("/cards/{cardId:guid}", GetCard);
        board.MapPut("/cards/{cardId:guid}", SaveCard);
    }

    private static async Task<IResult> AddCard(Guid boardId, Guid listId, AddCardRequest request, AppDbContext db)
    {
        var (title, refused) = Names.Check(request.Title, AddCardRequest.TitleMaxLength, "Card", "title");
        if (refused is not null)
            return refused;

        if (!await db.ListsOf(boardId).AnyAsync(l => l.Id == listId))
            return Results.NotFound();

        var card = new Card { ListId = listId, Title = title, Position = await db.BottomOfAsync(listId) };
        db.Cards.Add(card);
        await db.SaveChangesAsync();

        return Results.Created(
            $"/api/boards/{boardId}/cards/{card.Id}",
            await db.Cards.Where(c => c.Id == card.Id).ToDtos().SingleAsync());
    }

    private static async Task<IResult> GetCard(Guid boardId, Guid cardId, AppDbContext db)
    {
        var card = await db.CardsOf(boardId).Where(c => c.Id == cardId).ToDtos().SingleOrDefaultAsync();
        return card is null ? Results.NotFound() : Results.Ok(card);
    }

    /// <summary>
    /// Applies the whole card dialog. Everything is changed on the tracked entities and written at the end in one
    /// go, so a save is applied completely or not at all.
    /// </summary>
    private static async Task<IResult> SaveCard(
        Guid boardId, Guid cardId, SaveCardRequest request, AppDbContext db)
    {
        var card = await db.CardsOf(boardId)
            .Include(c => c.Labels)
            .Include(c => c.Checklist)
            .Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
            return Results.NotFound();

        var (title, refused) = Names.Check(request.Title, AddCardRequest.TitleMaxLength, "Card", "title");
        if (refused is not null)
            return refused;
        if (request.Description.Length > SaveCardRequest.DescriptionMaxLength)
            return Refuse.BadRequest(
                $"A description has at most {SaveCardRequest.DescriptionMaxLength} characters.");
        if (!CardChecklist.AreItems(request.Checklist))
            return Refuse.BadRequest(
                $"A checklist item needs a text of at most {ChecklistItemDraft.TextMaxLength} characters.");
        if (card.Version != request.Version)
            return Refuse.CardOutOfDate();

        card.Title = title;
        card.Description = request.Description;
        card.DueDate = request.DueDate;

        if (card.ListId != request.ListId)
        {
            if (!await db.ListsOf(boardId).AnyAsync(l => l.Id == request.ListId))
                return Refuse.Conflict("The list you chose is no longer on the board.");
            card.Position = await db.BottomOfAsync(request.ListId);
            card.ListId = request.ListId;
        }

        if (!await PutLabelsOnAsync(db, boardId, card, request.LabelIds))
            return Refuse.BadRequest("A Card takes the Labels of its own Board only.");

        if (!CardChecklist.Apply(db, card, request.Checklist))
            return Refuse.BadRequest("That card has no such checklist item.");

        if (await PutAssigneesOnAsync(db, boardId, card, request.AssigneeIds) is { } notAssignable)
            return Refuse.Conflict(notAssignable);

        // Each further field of the dialog is applied here, above the version.
        if (db.ChangeTracker.HasChanges())
            card.Version++;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    /// <summary>
    /// Makes the Card's Labels these ones, in this order. False, changing nothing, when one is not the Board's.
    /// </summary>
    private static async Task<bool> PutLabelsOnAsync(
        AppDbContext db, Guid boardId, Card card, IReadOnlyList<Guid> labelIds)
    {
        Guid[] wanted = [.. labelIds.Distinct()];
        if (await db.LabelsOf(boardId).CountAsync(l => wanted.Contains(l.Id)) != wanted.Length)
            return false;

        card.Labels.RemoveAll(l => !wanted.Contains(l.LabelId));
        for (var position = 0; position < wanted.Length; position++)
        {
            var onCard = card.Labels.SingleOrDefault(l => l.LabelId == wanted[position]);
            if (onCard is null)
                card.Labels.Add(new CardLabel { LabelId = wanted[position], Position = position });
            else
                onCard.Position = position;
        }

        return true;
    }

    /// <summary>
    /// Makes these Users the Card's Assignees. Says why not, changing nothing, when one to be added cannot be one.
    /// </summary>
    private static async Task<string?> PutAssigneesOnAsync(
        AppDbContext db, Guid boardId, Card card, IReadOnlyList<Guid> userIds)
    {
        Guid[] wanted = [.. userIds.Distinct()];
        Guid[] added = [.. wanted.Except(card.Assignees.Select(a => a.UserId))];
        var roles = await db.Memberships
            .Where(m => m.BoardId == boardId && added.Contains(m.UserId))
            .Select(m => m.Role)
            .ToListAsync();
        if (roles.Count != added.Length)
            return "Someone you assigned is not a member of this board.";
        if (!roles.All(role => BoardPermissions.CanBeAssigned(role)))
            return "A Viewer cannot be assigned to a card.";

        card.Assignees.RemoveAll(a => !wanted.Contains(a.UserId));
        card.Assignees.AddRange(added.Select(userId => new Assignee { BoardId = boardId, UserId = userId }));
        return null;
    }
}
