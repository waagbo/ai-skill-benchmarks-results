using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

/// <summary>Lists, cards and labels. Every id from the request is looked up inside the board that was checked.</summary>
public static class ContentApi
{
    public static void MapContent(this WebApplication app)
    {
        var board = app.MapGroup("/api/boards/{boardId:guid}");
        MapLists(board);
        MapCards(board);
        MapLabels(board);
    }

    private static void MapLists(RouteGroupBuilder board)
    {
        board.MapPost("/lists", (Guid boardId, NameRequest request, ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, async db =>
            {
                if (Rules.CheckText(request.Name, "Name", Limits.Name) is { } error) return Problems.Invalid(error);
                var list = new BoardList
                {
                    BoardId = boardId,
                    Name = request.Name.Trim(),
                    Position = 1 + (await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position) ?? -1),
                };
                db.Lists.Add(list);
                await db.SaveChangesAsync();
                return Results.Ok(new CreatedResponse(list.Id));
            }));

        board.MapPut("/lists/{listId:guid}", (Guid boardId, Guid listId, NameRequest request, ClaimsPrincipal user,
            BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            if (Rules.CheckText(request.Name, "Name", Limits.Name) is { } error) return Problems.Invalid(error);
            var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
            if (list is null) return Problems.NotFound("The list");
            list.Name = request.Name.Trim();
            return Results.NoContent();
        }));

        board.MapPost("/lists/{listId:guid}/move", (Guid boardId, Guid listId, MoveListRequest request,
            ClaimsPrincipal user, BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
            var from = lists.FindIndex(l => l.Id == listId);
            if (from < 0) return Problems.NotFound("The list");
            var moving = lists[from];
            var to = (int)Math.Clamp((long)from + request.Offset, 0, lists.Count - 1);
            lists.RemoveAt(from);
            lists.Insert(to, moving);
            for (var i = 0; i < lists.Count; i++) lists[i].Position = i;
            return Results.NoContent();
        }));
    }

    private static void MapCards(RouteGroupBuilder board)
    {
        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, CreateCardRequest request,
            ClaimsPrincipal user, BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            if (Rules.CheckText(request.Title, "Title", Limits.Title) is { } error) return Problems.Invalid(error);
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                return Problems.NotFound("The list");
            var card = new Card { ListId = listId, Title = request.Title.Trim(), Position = await End(db, listId) };
            db.Cards.Add(card);
            await db.SaveChangesAsync();
            return Results.Ok(new CreatedResponse(card.Id));
        }));

        board.MapPost("/cards/{cardId:guid}/move", (Guid boardId, Guid cardId, MoveCardRequest request,
            ClaimsPrincipal user, BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            var card = await Find(db, boardId, cardId);
            if (card is null) return Problems.NotFound("The card");
            if (card.ArchivedAt is not null) return Problems.Conflict("This card was removed from the board.");
            if (!await db.Lists.AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId))
                return Problems.NotFound("The list");

            var target = await db.Cards
                .Where(c => c.ListId == request.ListId && c.ArchivedAt == null && c.Id != cardId)
                .OrderBy(c => c.Position).ToListAsync();
            target.Add(card);
            var order = Rules.Place(target.Select(c => c.Id), cardId, request.BeforeCardId);
            card.ListId = request.ListId;
            foreach (var each in target) each.Position = order.IndexOf(each.Id);
            return Results.NoContent();
        }));

        board.MapPut("/cards/{cardId:guid}", (Guid boardId, Guid cardId, UpdateCardRequest request,
            ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, db => Update(db, boardId, cardId, request)));

        board.MapPost("/cards/{cardId:guid}/archive", (Guid boardId, Guid cardId, ClaimsPrincipal user,
            BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            var card = await Find(db, boardId, cardId);
            if (card is null) return Problems.NotFound("The card");
            card.ArchivedAt ??= DateTimeOffset.UtcNow;
            return Results.NoContent();
        }));

        board.MapPost("/cards/{cardId:guid}/restore", (Guid boardId, Guid cardId, ClaimsPrincipal user,
            BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            var card = await Find(db, boardId, cardId);
            if (card is null) return Problems.NotFound("The card");
            if (card.ArchivedAt is null) return Results.NoContent();
            card.Position = await End(db, card.ListId);
            card.ArchivedAt = null;
            return Results.NoContent();
        }));

        // Only reads, but goes through the same check of membership.
        board.MapGet("/archived", (Guid boardId, ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, async db => Results.Ok(await db.Cards
                .Where(c => c.List.BoardId == boardId && c.ArchivedAt != null)
                .OrderByDescending(c => c.ArchivedAt)
                .Select(c => new ArchivedCardDto(c.Id, c.Title, c.List.Name, c.ArchivedAt!.Value))
                .ToListAsync())));
    }

    private static async Task<IResult> Update(BoardDb db, Guid boardId, Guid cardId, UpdateCardRequest request)
    {
        var checklist = request.Checklist ?? [];
        var error = Rules.CheckText(request.Title, "Title", Limits.Title)
            ?? Rules.CheckText(request.Description, "Description", Limits.Description, required: false)
            ?? (checklist.Count > Limits.ChecklistItems
                ? $"A checklist can have at most {Limits.ChecklistItems} items." : null)
            ?? checklist.Select(i => Rules.CheckText(i.Text, "Checklist item", Limits.ChecklistItem))
                .FirstOrDefault(e => e is not null);
        if (error is not null) return Problems.Invalid(error);

        var card = await db.Cards.AsSplitQuery()
            .Include(c => c.Checklist).Include(c => c.Labels).Include(c => c.Assignees)
            .SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);
        if (card is null) return Problems.NotFound("The card");
        if (card.ArchivedAt is not null) return Problems.Conflict("This card was removed from the board.");
        if (card.Version != request.Version)
            return Problems.Conflict("Someone else changed this card after you opened it.");

        var labelIds = (request.LabelIds ?? []).Distinct().ToList();
        if (await db.Labels.CountAsync(l => l.BoardId == boardId && labelIds.Contains(l.Id)) != labelIds.Count)
            return Problems.Invalid("A label does not belong to this board.");

        var assigneeIds = (request.AssigneeIds ?? []).Distinct().ToList();
        var memberIds = await db.Members.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync();
        if (assigneeIds.Except(memberIds).Any())
            return Problems.Invalid("Only members of the board can be assigned.");

        if (request.ListId is { } listId && listId != card.ListId)
        {
            if (!await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == boardId))
                return Problems.NotFound("The list");
            card.Position = await End(db, listId);
            card.ListId = listId;
        }

        card.Title = request.Title.Trim();
        card.Description = request.Description?.Trim() ?? "";
        card.DueDate = request.DueDate;
        card.Version++;

        card.Labels.RemoveAll(l => !labelIds.Contains(l.LabelId));
        card.Labels.AddRange(labelIds.Except(card.Labels.Select(l => l.LabelId)).ToList()
            .Select(id => new CardLabel { CardId = cardId, LabelId = id }));

        // Assignments of former members are kept, so they come back with the member.
        card.Assignees.RemoveAll(a => memberIds.Contains(a.UserId) && !assigneeIds.Contains(a.UserId));
        card.Assignees.AddRange(assigneeIds.Except(card.Assignees.Select(a => a.UserId)).ToList()
            .Select(id => new CardAssignee { CardId = cardId, UserId = id }));

        db.ChecklistItems.RemoveRange(card.Checklist);
        db.ChecklistItems.AddRange(checklist.Select((item, i) =>
            new ChecklistItem { CardId = cardId, Text = item.Text.Trim(), Done = item.Done, Position = i }));

        return Results.NoContent();
    }

    private static void MapLabels(RouteGroupBuilder board)
    {
        board.MapPost("/labels", (Guid boardId, CreateLabelRequest request, ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, async db =>
            {
                if (!Enum.IsDefined(request.Colour)) return Problems.Invalid("Choose one of the colours.");
                if (await CheckLabelName(db, boardId, request.Name, null) is { } problem) return problem;
                var label = new Label { BoardId = boardId, Name = request.Name.Trim(), Colour = request.Colour };
                db.Labels.Add(label);
                await db.SaveChangesAsync();
                return Results.Ok(new CreatedResponse(label.Id));
            }));

        board.MapPut("/labels/{labelId:guid}", (Guid boardId, Guid labelId, NameRequest request, ClaimsPrincipal user,
            BoardChanges changes) => changes.Run(boardId, user, async db =>
        {
            var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId);
            if (label is null) return Problems.NotFound("The label");
            if (await CheckLabelName(db, boardId, request.Name, labelId) is { } problem) return problem;
            label.Name = request.Name.Trim();
            return Results.NoContent();
        }));
    }

    /// <summary>Names are unique on a board, so the text alone tells two labels apart.</summary>
    private static async Task<IResult?> CheckLabelName(BoardDb db, Guid boardId, string? name, Guid? except)
    {
        if (Rules.CheckText(name, "Name", Limits.LabelName) is { } error) return Problems.Invalid(error);
        var lower = name!.Trim().ToLower();
        return await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != except && l.Name.ToLower() == lower)
            ? Problems.Conflict("There is already a label with this name.")
            : null;
    }

    private static Task<Card?> Find(BoardDb db, Guid boardId, Guid cardId) =>
        db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.List.BoardId == boardId);

    private static async Task<int> End(BoardDb db, Guid listId) =>
        1 + (await db.Cards.Where(c => c.ListId == listId).MaxAsync(c => (int?)c.Position) ?? -1);
}
