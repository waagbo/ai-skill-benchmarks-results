using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Services;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Endpoints;

public static class BoardEndpoints
{
    private static readonly HashSet<string> AllowedColors = new(StringComparer.OrdinalIgnoreCase)
    {
        "purple", "yellow", "blue", "pink", "teal", "green", "orange", "gray"
    };

    public static void MapBoardEndpoints(IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/boards").RequireAuthorization();
        group.AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            if (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method))
            {
                return await next(context);
            }

            if (!request.Headers.TryGetValue("X-TaskBoard-Client", out var value) || value.ToString() != "1")
            {
                return Results.BadRequest(new ErrorResponse { Message = "The request header is missing." });
            }

            return await next(context);
        });

        group.MapGet("", GetBoards);
        group.MapPost("", CreateBoard);
        group.MapGet("/{boardId:guid}", GetBoard);
        group.MapPost("/{boardId:guid}/lists", AddList);
        group.MapPut("/{boardId:guid}/lists/reorder", ReorderLists);
        group.MapPut("/{boardId:guid}/lists/{listId:guid}", RenameList);
        group.MapPost("/{boardId:guid}/cards", AddCard);
        group.MapPut("/{boardId:guid}/cards/{cardId:guid}", UpdateCard);
        group.MapPut("/{boardId:guid}/cards/{cardId:guid}/move", MoveCard);
        group.MapDelete("/{boardId:guid}/cards/{cardId:guid}", DeleteCard);
        group.MapPost("/{boardId:guid}/members", AddMember);
        group.MapDelete("/{boardId:guid}/members/{userId:guid}", RemoveMember);
        group.MapPost("/{boardId:guid}/labels", CreateLabel);
    }

    private static async Task<IResult> GetBoards(
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        var boards = await db.Boards.AsNoTracking()
            .Where(board => board.Members.Any(member => member.Id == userId.Value))
            .Include(board => board.Owner)
            .Include(board => board.Members)
            .Include(board => board.Lists)
                .ThenInclude(list => list.Cards)
            .AsSplitQuery()
            .OrderBy(board => board.Name)
            .ToListAsync(cancellationToken);

        return Results.Ok(boards.Select(Mappings.ToSummary));
    }

    private static async Task<IResult> CreateBoard(
        CreateBoardRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        var name = Clean(request.Name, 100);
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        if (name is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a board name with at most 100 characters." });
        }

        var owner = await db.Users.FindAsync([userId.Value], cancellationToken);
        if (owner is null)
        {
            return Results.Unauthorized();
        }

        var board = new Board
        {
            Name = name,
            Owner = owner,
            Members = [owner],
            Labels = SeedData.CreateDefaultLabels()
        };
        db.Boards.Add(board);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Created($"/api/boards/{board.Id}", Mappings.ToSummary(board));
    }

    private static async Task<IResult> GetBoard(
        Guid boardId,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        if (!userId.HasValue)
        {
            return Results.Unauthorized();
        }

        var board = await BoardQueries.FindMemberBoardAsync(db, boardId, userId.Value, true, cancellationToken);
        return board is null ? Results.NotFound() : Results.Ok(Mappings.ToDto(board));
    }

    private static async Task<IResult> AddList(
        Guid boardId,
        CreateListRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var name = Clean(request.Name, 100);
        if (name is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a list name with at most 100 characters." });
        }

        var highestPosition = await db.Lists.Where(list => list.BoardId == boardId)
            .Select(list => (int?)list.Position).MaxAsync(cancellationToken);
        var list = new TaskList
        {
            BoardId = boardId,
            Name = name,
            Position = (highestPosition ?? -1) + 1
        };
        db.Lists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(list));
    }

    private static async Task<IResult> RenameList(
        Guid boardId,
        Guid listId,
        UpdateListRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var name = Clean(request.Name, 100);
        if (name is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a list name with at most 100 characters." });
        }

        var list = await db.Lists.SingleOrDefaultAsync(
            candidate => candidate.Id == listId && candidate.BoardId == boardId,
            cancellationToken);
        if (list is null)
        {
            return Results.NotFound();
        }

        list.Name = name;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(list));
    }

    private static async Task<IResult> ReorderLists(
        Guid boardId,
        ReorderListsRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var lists = await db.Lists.Where(list => list.BoardId == boardId).ToListAsync(cancellationToken);
        var listIds = request.ListIds ?? [];
        if (listIds.Count != lists.Count
            || listIds.Distinct().Count() != listIds.Count
            || listIds.Any(id => lists.All(list => list.Id != id)))
        {
            return Results.BadRequest(new ErrorResponse { Message = "The list order is not valid." });
        }

        for (var index = 0; index < listIds.Count; index++)
        {
            lists.Single(list => list.Id == listIds[index]).Position = index;
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }

    private static async Task<IResult> AddCard(
        Guid boardId,
        CreateCardRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var title = Clean(request.Title, 200);
        if (title is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a card title with at most 200 characters." });
        }

        var listExists = await db.Lists.AnyAsync(
            list => list.Id == request.ListId && list.BoardId == boardId,
            cancellationToken);
        if (!listExists)
        {
            return Results.NotFound();
        }

        var highestPosition = await db.Cards.Where(card => card.ListId == request.ListId)
            .Select(card => (int?)card.Position).MaxAsync(cancellationToken);
        var card = new Card
        {
            ListId = request.ListId,
            Title = title,
            Position = (highestPosition ?? -1) + 1
        };
        db.Cards.Add(card);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(card));
    }

    private static async Task<IResult> UpdateCard(
        Guid boardId,
        Guid cardId,
        UpdateCardRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var title = Clean(request.Title, 200);
        if (title is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a card title with at most 200 characters." });
        }

        var description = request.Description?.Trim() ?? string.Empty;
        if (description.Length > 4000)
        {
            return Results.BadRequest(new ErrorResponse { Message = "The description is too long." });
        }

        var card = await db.Cards
            .Include(candidate => candidate.Labels)
            .Include(candidate => candidate.Assignees)
            .Include(candidate => candidate.Checklist)
            .SingleOrDefaultAsync(
                candidate => candidate.Id == cardId && candidate.List.BoardId == boardId,
                cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        var targetListExists = await db.Lists.AnyAsync(
            list => list.Id == request.ListId && list.BoardId == boardId,
            cancellationToken);
        if (!targetListExists)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Choose a list on this board." });
        }

        var labelIds = request.LabelIds ?? [];
        var labels = await db.Labels.Where(label => label.BoardId == boardId && labelIds.Contains(label.Id))
            .ToListAsync(cancellationToken);
        if (labels.Count != labelIds.Distinct().Count() || labels.Count != labelIds.Count)
        {
            return Results.BadRequest(new ErrorResponse { Message = "One or more labels are not valid." });
        }

        var assigneeIds = request.AssigneeIds ?? [];
        var members = await db.Boards.Where(board => board.Id == boardId)
            .SelectMany(board => board.Members)
            .Where(member => assigneeIds.Contains(member.Id))
            .ToListAsync(cancellationToken);
        if (members.Count != assigneeIds.Distinct().Count() || members.Count != assigneeIds.Count)
        {
            return Results.BadRequest(new ErrorResponse { Message = "One or more assignees are not board members." });
        }

        var checklist = request.Checklist ?? [];
        if (checklist.Any(item => Clean(item.Text, 500) is null))
        {
            return Results.BadRequest(new ErrorResponse { Message = "Each checklist item needs text with at most 500 characters." });
        }

        var existingItems = card.Checklist.ToDictionary(item => item.Id);
        var requestedIds = checklist.Where(item => item.Id != Guid.Empty).Select(item => item.Id).ToList();
        if (requestedIds.Distinct().Count() != requestedIds.Count || requestedIds.Any(id => !existingItems.ContainsKey(id)))
        {
            return Results.BadRequest(new ErrorResponse { Message = "The checklist is not valid." });
        }

        var retainedIds = requestedIds.ToHashSet();
        foreach (var item in card.Checklist.Where(item => !retainedIds.Contains(item.Id)).ToList())
        {
            card.Checklist.Remove(item);
            db.ChecklistItems.Remove(item);
        }

        for (var index = 0; index < checklist.Count; index++)
        {
            var requestedItem = checklist[index];
            if (requestedItem.Id != Guid.Empty)
            {
                var existingItem = existingItems[requestedItem.Id];
                existingItem.Text = requestedItem.Text.Trim();
                existingItem.IsDone = requestedItem.IsDone;
                existingItem.Position = index;
            }
            else
            {
                var newItem = new ChecklistItem
                {
                    Text = requestedItem.Text.Trim(),
                    IsDone = requestedItem.IsDone,
                    Position = index
                };
                db.ChecklistItems.Add(newItem);
                card.Checklist.Add(newItem);
            }
        }

        if (card.ListId != request.ListId)
        {
            var highestPosition = await db.Cards.Where(candidate => candidate.ListId == request.ListId)
                .Select(candidate => (int?)candidate.Position).MaxAsync(cancellationToken);
            card.ListId = request.ListId;
            card.Position = (highestPosition ?? -1) + 1;
        }

        card.Title = title;
        card.Description = description;
        card.DueDate = request.DueDate;
        card.Labels = labels;
        card.Assignees = members;
        card.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(card));
    }

    private static async Task<IResult> MoveCard(
        Guid boardId,
        Guid cardId,
        MoveCardRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var card = await db.Cards.SingleOrDefaultAsync(
            candidate => candidate.Id == cardId && candidate.List.BoardId == boardId,
            cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        var targetListExists = await db.Lists.AnyAsync(
            list => list.Id == request.ListId && list.BoardId == boardId,
            cancellationToken);
        if (!targetListExists)
        {
            return Results.BadRequest(new ErrorResponse { Message = "Choose a list on this board." });
        }

        var sourceCards = await db.Cards.Where(candidate => candidate.ListId == card.ListId)
            .OrderBy(candidate => candidate.Position).ToListAsync(cancellationToken);
        if (card.ListId == request.ListId)
        {
            sourceCards.RemoveAll(candidate => candidate.Id == card.Id);
            var newPosition = Math.Clamp(request.Position, 0, sourceCards.Count);
            sourceCards.Insert(newPosition, card);
            Reindex(sourceCards);
        }
        else
        {
            sourceCards.RemoveAll(candidate => candidate.Id == card.Id);
            Reindex(sourceCards);
            var targetCards = await db.Cards.Where(candidate => candidate.ListId == request.ListId)
                .OrderBy(candidate => candidate.Position).ToListAsync(cancellationToken);
            card.ListId = request.ListId;
            var newPosition = Math.Clamp(request.Position, 0, targetCards.Count);
            targetCards.Insert(newPosition, card);
            Reindex(targetCards);
        }

        card.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok();
    }

    private static async Task<IResult> DeleteCard(
        Guid boardId,
        Guid cardId,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var card = await db.Cards.SingleOrDefaultAsync(
            candidate => candidate.Id == cardId && candidate.List.BoardId == boardId,
            cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        var laterCards = await db.Cards.Where(candidate =>
                candidate.ListId == card.ListId && candidate.Position > card.Position)
            .ToListAsync(cancellationToken);
        foreach (var laterCard in laterCards)
        {
            laterCard.Position--;
        }

        db.Cards.Remove(card);
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> AddMember(
        Guid boardId,
        AddMemberRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var board = access.Board!;
        if (board.OwnerId != CurrentUser.GetUserId(principal))
        {
            return OwnerRequired();
        }

        await db.Entry(board).Collection(candidate => candidate.Members).LoadAsync(cancellationToken);
        var normalizedEmail = (request.Email ?? string.Empty).Trim().Normalize().ToUpperInvariant();
        var user = await db.Users.SingleOrDefaultAsync(
            candidate => candidate.NormalizedEmail == normalizedEmail,
            cancellationToken);
        if (user is null)
        {
            return Results.BadRequest(new ErrorResponse { Message = "No user has this email address." });
        }

        if (board.Members.Any(member => member.Id == user.Id))
        {
            return Results.Conflict(new ErrorResponse { Message = "This user is already a member." });
        }

        board.Members.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(user));
    }

    private static async Task<IResult> RemoveMember(
        Guid boardId,
        Guid userId,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var board = access.Board!;
        if (board.OwnerId != CurrentUser.GetUserId(principal))
        {
            return OwnerRequired();
        }

        if (board.OwnerId == userId)
        {
            return Results.BadRequest(new ErrorResponse { Message = "The board owner cannot be removed." });
        }

        await db.Entry(board).Collection(candidate => candidate.Members).LoadAsync(cancellationToken);
        var member = board.Members.SingleOrDefault(candidate => candidate.Id == userId);
        if (member is null)
        {
            return Results.NotFound();
        }

        board.Members.Remove(member);
        var assignedCards = await db.Cards.Include(card => card.Assignees)
            .Where(card => card.List.BoardId == boardId && card.Assignees.Any(user => user.Id == userId))
            .ToListAsync(cancellationToken);
        foreach (var card in assignedCards)
        {
            card.Assignees.RemoveAll(user => user.Id == userId);
        }

        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> CreateLabel(
        Guid boardId,
        CreateLabelRequest request,
        ClaimsPrincipal principal,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var access = await MemberAccess(db, boardId, principal, cancellationToken);
        if (access.Result is not null)
        {
            return access.Result;
        }

        var name = Clean(request.Name, 50);
        var color = (request.Color ?? string.Empty).Trim().ToLowerInvariant();
        if (name is null || !AllowedColors.Contains(color))
        {
            return Results.BadRequest(new ErrorResponse { Message = "Enter a label name and choose a valid colour." });
        }

        var normalizedName = name.ToUpperInvariant();
        var exists = await db.Labels.AnyAsync(
            label => label.BoardId == boardId && label.Name.ToUpper() == normalizedName,
            cancellationToken);
        if (exists)
        {
            return Results.Conflict(new ErrorResponse { Message = "This board already has that label." });
        }

        var label = new Label { BoardId = boardId, Name = name, Color = color };
        db.Labels.Add(label);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(Mappings.ToDto(label));
    }

    private static async Task<(Board? Board, IResult? Result)> MemberAccess(
        TaskBoardDbContext db,
        Guid boardId,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUser.GetUserId(principal);
        if (!userId.HasValue)
        {
            return (null, Results.Unauthorized());
        }

        var board = await BoardQueries.FindMemberBoardAsync(db, boardId, userId.Value, false, cancellationToken);
        return board is null ? (null, Results.NotFound()) : (board, null);
    }

    private static IResult OwnerRequired() => Results.Json(
        new ErrorResponse { Message = "Only the board owner can manage members." },
        statusCode: StatusCodes.Status403Forbidden);

    private static string? Clean(string? value, int maximumLength)
    {
        var cleaned = value?.Trim() ?? string.Empty;
        return cleaned.Length == 0 || cleaned.Length > maximumLength ? null : cleaned;
    }

    private static void Reindex(List<Card> cards)
    {
        for (var index = 0; index < cards.Count; index++)
        {
            cards[index].Position = index;
        }
    }
}
