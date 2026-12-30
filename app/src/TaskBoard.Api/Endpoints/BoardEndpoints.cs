using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;

namespace TaskBoard.Api.Endpoints;

public static class BoardEndpoints
{
    public static IEndpointRouteBuilder MapBoardEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        api.MapGet("/boards", GetBoards);
        api.MapPost("/boards", CreateBoard);
        api.MapGet("/boards/{boardId:guid}", GetBoard);
        api.MapGet("/boards/{boardId:guid}/members", GetMembers);
        api.MapPost("/boards/{boardId:guid}/members", AddMember);

        api.MapPost("/boards/{boardId:guid}/lists", CreateList);
        api.MapPatch("/lists/{listId:guid}", RenameList);
        api.MapPost("/lists/{listId:guid}/move", MoveList);

        api.MapPost("/lists/{listId:guid}/cards", CreateCard);
        api.MapGet("/cards/{cardId:guid}", GetCard);
        api.MapPatch("/cards/{cardId:guid}", UpdateCard);
        api.MapPost("/cards/{cardId:guid}/move", MoveCard);
        api.MapDelete("/cards/{cardId:guid}", DeleteCard);

        return app;
    }

    private static async Task<IResult> GetBoards(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var boards = await db.Boards
            .AsNoTracking()
            .Where(b => b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Lists).ThenInclude(l => l.Cards)
            .OrderBy(b => b.CreatedAt)
            .ToListAsync();

        var summaries = boards.Select(b => new BoardSummaryDto(
            b.Id,
            b.Name,
            b.Lists.Sum(l => l.Cards.Count),
            b.Lists.Count,
            b.Members
                .Select(m => m.User)
                .OrderBy(u => u.Name, StringComparer.OrdinalIgnoreCase)
                .Select(u => u.ToDto())
                .ToList()))
            .ToList();

        return Results.Ok(summaries);
    }

    private static async Task<IResult> CreateBoard(ClaimsPrincipal principal, CreateBoardRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > 120)
        {
            return Results.BadRequest(new ApiError("Give the board a name of 1 to 120 characters."));
        }

        var user = await db.Users.FindAsync(userId.Value);
        if (user is null)
        {
            return Results.Unauthorized();
        }

        var board = new Board
        {
            Id = Guid.NewGuid(),
            Name = name,
            CreatedAt = DateTime.UtcNow,
        };
        board.Members.Add(new BoardMember { Board = board, User = user, UserId = user.Id, Role = BoardRole.Owner });

        for (var i = 0; i < SeedData.DefaultLabels.Length; i++)
        {
            var (labelName, colorKey) = SeedData.DefaultLabels[i];
            board.Labels.Add(new Label
            {
                Id = Guid.NewGuid(),
                Board = board,
                Name = labelName,
                ColorKey = colorKey,
                Position = i,
            });
        }

        db.Boards.Add(board);
        await db.SaveChangesAsync();

        var dto = new BoardDto(
            board.Id,
            board.Name,
            true,
            [user.ToDto()],
            [],
            board.Labels.OrderBy(l => l.Position).Select(l => new LabelDto(l.Id, l.Name, l.ColorKey)).ToList());

        return Results.Created($"/api/boards/{board.Id}", dto);
    }

    private static async Task<IResult> GetBoard(Guid boardId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var board = await db.FindBoardForMemberAsync(boardId, userId.Value);
        return board is null ? Results.NotFound() : Results.Ok(board.ToDto(userId.Value));
    }

    private static async Task<IResult> GetMembers(Guid boardId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var board = await db.Boards
            .AsNoTracking()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Members.Any(m => m.UserId == userId));

        if (board is null)
        {
            return Results.NotFound();
        }

        var members = board.Members
            .OrderByDescending(m => m.Role == BoardRole.Owner)
            .ThenBy(m => m.User.Name, StringComparer.OrdinalIgnoreCase)
            .Select(m => m.ToMemberDto())
            .ToList();

        return Results.Ok(members);
    }

    private static async Task<IResult> AddMember(Guid boardId, ClaimsPrincipal principal, AddMemberRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var board = await db.Boards
            .Include(b => b.Members).ThenInclude(m => m.User)
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Members.Any(m => m.UserId == userId));
        if (board is null)
        {
            return Results.NotFound();
        }

        if (!board.Members.Any(m => m.UserId == userId && m.Role == BoardRole.Owner))
        {
            return Results.Json(new ApiError("Only the board owner can add members."), statusCode: StatusCodes.Status403Forbidden);
        }

        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null)
        {
            return Results.NotFound(new ApiError("There is no user with that email address."));
        }

        if (board.Members.Any(m => m.UserId == user.Id))
        {
            return Results.Conflict(new ApiError($"{user.Name} is already a member of this board."));
        }

        var member = new BoardMember { Board = board, BoardId = board.Id, User = user, UserId = user.Id, Role = BoardRole.Member };
        board.Members.Add(member);
        await db.SaveChangesAsync();

        return Results.Created($"/api/boards/{boardId}/members/{user.Id}", member.ToMemberDto());
    }

    private static async Task<IResult> CreateList(Guid boardId, ClaimsPrincipal principal, CreateListRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var board = await db.Boards
            .Include(b => b.Lists)
            .FirstOrDefaultAsync(b => b.Id == boardId && b.Members.Any(m => m.UserId == userId));
        if (board is null)
        {
            return Results.NotFound();
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > 120)
        {
            return Results.BadRequest(new ApiError("Give the list a name of 1 to 120 characters."));
        }

        var list = new BoardList
        {
            Id = Guid.NewGuid(),
            BoardId = board.Id,
            Name = name,
            Position = board.Lists.Count == 0 ? 0 : board.Lists.Max(l => l.Position) + 1,
        };

        db.Lists.Add(list);
        await db.SaveChangesAsync();

        return Results.Created($"/api/lists/{list.Id}", new ListDto(list.Id, list.Name, list.Position, []));
    }

    private static async Task<IResult> RenameList(Guid listId, ClaimsPrincipal principal, RenameListRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var list = await db.Lists
            .Include(l => l.Cards)
            .FirstOrDefaultAsync(l => l.Id == listId && l.Board.Members.Any(m => m.UserId == userId));
        if (list is null)
        {
            return Results.NotFound();
        }

        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length is 0 or > 120)
        {
            return Results.BadRequest(new ApiError("Give the list a name of 1 to 120 characters."));
        }

        list.Name = name;
        await db.SaveChangesAsync();

        return Results.Ok(list.ToDto());
    }

    private static async Task<IResult> MoveList(Guid listId, ClaimsPrincipal principal, MoveListRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        if (request.Offset is not (-1 or 1))
        {
            return Results.BadRequest(new ApiError("The move offset must be -1 or 1."));
        }

        var list = await db.Lists
            .Include(l => l.Board).ThenInclude(b => b.Lists)
            .FirstOrDefaultAsync(l => l.Id == listId && l.Board.Members.Any(m => m.UserId == userId));
        if (list is null)
        {
            return Results.NotFound();
        }

        var ordered = list.Board.Lists.OrderBy(l => l.Position).ToList();
        var index = ordered.FindIndex(l => l.Id == list.Id);
        var target = index + request.Offset;
        if (index < 0 || target < 0 || target >= ordered.Count)
        {
            return Results.NoContent();
        }

        (ordered[index], ordered[target]) = (ordered[target], ordered[index]);
        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].Position = i;
        }

        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> CreateCard(Guid listId, ClaimsPrincipal principal, CreateCardRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var list = await db.Lists
            .Include(l => l.Cards)
            .FirstOrDefaultAsync(l => l.Id == listId && l.Board.Members.Any(m => m.UserId == userId));
        if (list is null)
        {
            return Results.NotFound();
        }

        var title = (request.Title ?? string.Empty).Trim();
        if (title.Length is 0 or > 300)
        {
            return Results.BadRequest(new ApiError("Give the card a title of 1 to 300 characters."));
        }

        var card = new Card
        {
            Id = Guid.NewGuid(),
            ListId = list.Id,
            Title = title,
            Description = string.Empty,
            Position = list.Cards.Count == 0 ? 0 : list.Cards.Max(c => c.Position) + 1,
            CreatedAt = DateTime.UtcNow,
        };

        db.Cards.Add(card);
        await db.SaveChangesAsync();

        return Results.Created($"/api/cards/{card.Id}", card.ToDto());
    }

    private static async Task<IResult> GetCard(Guid cardId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var card = await db.FindCardForMemberAsync(cardId, userId.Value);
        return card is null ? Results.NotFound() : Results.Ok(card.ToDto());
    }

    private static async Task<IResult> UpdateCard(Guid cardId, ClaimsPrincipal principal, UpdateCardRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var card = await db.FindCardForMemberAsync(cardId, userId.Value);
        if (card is null)
        {
            return Results.NotFound();
        }

        var title = (request.Title ?? string.Empty).Trim();
        if (title.Length is 0 or > 300)
        {
            return Results.BadRequest(new ApiError("Give the card a title of 1 to 300 characters."));
        }

        var targetList = await db.Lists
            .Include(l => l.Cards)
            .FirstOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == card.List.BoardId);
        if (targetList is null)
        {
            return Results.BadRequest(new ApiError("The card can only move to a list on the same board."));
        }

        card.Title = title;
        card.Description = request.Description ?? string.Empty;
        card.DueDate = request.DueDate;

        if (card.ListId != targetList.Id)
        {
            card.ListId = targetList.Id;
            card.List = targetList;
            card.Position = targetList.Cards.Count == 0 ? 0 : targetList.Cards.Max(c => c.Position) + 1;
        }

        var boardId = targetList.BoardId;
        var boardLabels = await db.Labels.Where(l => l.BoardId == boardId).ToListAsync();
        var boardMemberIds = await db.BoardMembers.Where(m => m.BoardId == boardId).Select(m => m.UserId).ToListAsync();
        var boardMembers = await db.Users.Where(u => boardMemberIds.Contains(u.Id)).ToListAsync();

        var requestedLabelIds = request.LabelIds ?? [];
        var allowedLabels = requestedLabelIds.ToHashSet();
        foreach (var existing in card.Labels.Where(cl => !allowedLabels.Contains(cl.LabelId)).ToList())
        {
            card.Labels.Remove(existing);
            db.CardLabels.Remove(existing);
        }

        var currentLabelIds = card.Labels.Select(cl => cl.LabelId).ToHashSet();
        foreach (var label in boardLabels.Where(l => allowedLabels.Contains(l.Id) && !currentLabelIds.Contains(l.Id)))
        {
            var cardLabel = new CardLabel { Card = card, CardId = card.Id, Label = label, LabelId = label.Id };
            card.Labels.Add(cardLabel);
            db.CardLabels.Add(cardLabel);
        }

        var labelPosition = 0;
        foreach (var labelId in requestedLabelIds)
        {
            var cardLabel = card.Labels.FirstOrDefault(cl => cl.LabelId == labelId);
            if (cardLabel is not null)
            {
                cardLabel.Position = labelPosition++;
            }
        }

        var allowedAssignees = (request.AssigneeIds ?? []).ToHashSet();
        foreach (var existing in card.Assignees.Where(a => !allowedAssignees.Contains(a.UserId)).ToList())
        {
            card.Assignees.Remove(existing);
            db.CardAssignees.Remove(existing);
        }

        var currentAssigneeIds = card.Assignees.Select(a => a.UserId).ToHashSet();
        foreach (var member in boardMembers.Where(u => allowedAssignees.Contains(u.Id) && !currentAssigneeIds.Contains(u.Id)))
        {
            var cardAssignee = new CardAssignee { Card = card, CardId = card.Id, User = member, UserId = member.Id };
            card.Assignees.Add(cardAssignee);
            db.CardAssignees.Add(cardAssignee);
        }

        var existingChecklist = card.Checklist.ToList();
        var keptChecklistIds = new HashSet<Guid>();
        var position = 0;
        foreach (var item in request.Checklist ?? [])
        {
            var text = (item.Text ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                continue;
            }

            var checklistItem = item.Id is Guid itemId
                ? existingChecklist.FirstOrDefault(i => i.Id == itemId)
                : null;

            if (checklistItem is null)
            {
                checklistItem = new ChecklistItem
                {
                    Id = Guid.NewGuid(),
                    Card = card,
                    CardId = card.Id,
                };
                card.Checklist.Add(checklistItem);
                db.ChecklistItems.Add(checklistItem);
            }

            checklistItem.Text = text.Length > 300 ? text[..300] : text;
            checklistItem.IsCompleted = item.IsCompleted;
            checklistItem.Position = position++;
            keptChecklistIds.Add(checklistItem.Id);
        }

        foreach (var removed in existingChecklist.Where(i => !keptChecklistIds.Contains(i.Id)))
        {
            card.Checklist.Remove(removed);
            db.ChecklistItems.Remove(removed);
        }

        await db.SaveChangesAsync();

        var updated = await db.FindCardForMemberAsync(cardId, userId.Value);
        return updated is null ? Results.NotFound() : Results.Ok(updated.ToDto());
    }

    private static async Task<IResult> MoveCard(Guid cardId, ClaimsPrincipal principal, MoveCardRequest request, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var card = await db.Cards
            .Include(c => c.List)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.List.Board.Members.Any(m => m.UserId == userId));
        if (card is null)
        {
            return Results.NotFound();
        }

        var targetList = await db.Lists.FirstOrDefaultAsync(l => l.Id == request.ToListId && l.BoardId == card.List.BoardId);
        if (targetList is null)
        {
            return Results.BadRequest(new ApiError("The card can only move to a list on the same board."));
        }

        var sourceListId = card.ListId;
        var destination = (await db.Cards
                .Where(c => c.ListId == targetList.Id && c.Id != card.Id)
                .OrderBy(c => c.Position)
                .ToListAsync());

        var index = Math.Clamp(request.ToIndex, 0, destination.Count);
        card.ListId = targetList.Id;
        destination.Insert(index, card);
        for (var i = 0; i < destination.Count; i++)
        {
            destination[i].Position = i;
        }

        if (sourceListId != targetList.Id)
        {
            var source = await db.Cards
                .Where(c => c.ListId == sourceListId && c.Id != card.Id)
                .OrderBy(c => c.Position)
                .ToListAsync();
            for (var i = 0; i < source.Count; i++)
            {
                source[i].Position = i;
            }
        }

        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteCard(Guid cardId, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = principal.GetUserId();
        if (userId is null)
        {
            return Results.Unauthorized();
        }

        var card = await db.Cards
            .Include(c => c.List)
            .FirstOrDefaultAsync(c => c.Id == cardId && c.List.Board.Members.Any(m => m.UserId == userId));
        if (card is null)
        {
            return Results.NotFound();
        }

        db.Cards.Remove(card);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
