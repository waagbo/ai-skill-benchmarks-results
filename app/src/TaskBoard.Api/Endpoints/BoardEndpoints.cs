using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Validation;

namespace TaskBoard.Api.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoards(this IEndpointRouteBuilder routes)
    {
        var boards = routes.MapGroup("/api/boards");
        boards.MapGet("", GetBoards);
        boards.MapPost("", CreateBoard);

        var board = boards.MapGroup("/{boardId:guid}").AddEndpointFilter<BoardAccess>();
        board.MapGet("", GetBoard);
        board.MapDelete("", DeleteBoard);
        board.MapPost("/members", AddMember);
        board.MapDelete("/members/{userId:guid}", RemoveMember);
        board.MapPost("/labels", AddLabel);
        board.MapPut("/labels/{labelId:guid}", UpdateLabel);
        board.MapLists();
        board.MapCards();
    }

    private static async Task<IResult> GetBoards(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = user.Id();
        return Results.Ok(await db.Boards
            .Where(b => b.Members.Any(m => m.UserId == userId))
            .OrderBy(b => b.CreatedAt)
            .Select(b => new BoardSummaryDto(b.Id, b.Name, b.OwnerId == userId))
            .ToListAsync());
    }

    private static async Task<IResult> CreateBoard(NameRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        if (Required(request.Name, Limits.Name) is not { } name)
        {
            return Invalid($"A board needs a name of at most {Limits.Name} characters.");
        }

        var board = SeedData.DefaultBoard(name, user.Id());
        db.Boards.Add(board);
        await db.SaveChangesAsync();
        return Results.Ok(new CreatedDto(board.Id));
    }

    private static async Task<IResult> GetBoard(Guid boardId, AppDbContext db)
    {
        // One snapshot, so that a change in between the queries cannot produce a half-changed board.
        await using var snapshot = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);

        var board = await db.Boards.AsNoTracking().AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.RemovedAt == null)).ThenInclude(c => c.Labels).ThenInclude(l => l.Label)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.RemovedAt == null)).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists).ThenInclude(l => l.Cards.Where(c => c.RemovedAt == null)).ThenInclude(c => c.Checklist)
            .SingleAsync(b => b.Id == boardId);

        return Results.Ok(new BoardDto(
            board.Id, board.Name, board.OwnerId,
            [.. board.Members.Select(m => m.User).OrderBy(u => u.Name).Select(u => u.ToDto())],
            [.. board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Colour))],
            [.. board.Lists.OrderBy(l => l.Position).Select(l => new ListDto(l.Id, l.Name,
                [.. l.Cards.OrderBy(c => c.Position).Select(c => new CardDto(
                    c.Id, c.Title, c.Description, c.DueDate, c.Version,
                    [.. c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId)],
                    [.. c.Assignees.Select(a => a.UserId)],
                    [.. c.Checklist.OrderBy(i => i.Position).Select(i => new ChecklistItemDto(i.Text, i.Done))]))]))]));
    }

    private static async Task<bool> IsOwner(AppDbContext db, Guid boardId, ClaimsPrincipal user)
    {
        var userId = user.Id();
        return await db.Boards.AnyAsync(b => b.Id == boardId && b.OwnerId == userId);
    }

    private static async Task<IResult> DeleteBoard(Guid boardId, ClaimsPrincipal user, AppDbContext db)
    {
        if (!await IsOwner(db, boardId, user))
        {
            return Results.Forbid();
        }

        await db.Boards.Where(b => b.Id == boardId).ExecuteDeleteAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> AddMember(Guid boardId, AddMemberRequest request, ClaimsPrincipal user,
        AppDbContext db, UserManager<AppUser> users)
    {
        if (!await IsOwner(db, boardId, user))
        {
            return Results.Forbid();
        }

        if (await users.FindByEmailAsync(request.Email?.Trim() ?? "") is not { } added)
        {
            return Invalid("No user has this email address.");
        }

        if (await db.Members.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id))
        {
            return Invalid($"{added.Name} is already a member.");
        }

        db.Members.Add(new BoardMember { BoardId = boardId, UserId = added.Id });
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveMember(Guid boardId, Guid userId, ClaimsPrincipal user, AppDbContext db)
    {
        if (!await IsOwner(db, boardId, user))
        {
            return Results.Forbid();
        }

        if (userId == user.Id())
        {
            return Invalid("The owner cannot leave the board.");
        }

        if (await db.Members.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId) is not { } member)
        {
            return Results.NotFound();
        }

        var cards = await db.Cards.Include(c => c.Assignees)
            .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
            .ToListAsync();
        foreach (var card in cards)
        {
            card.Assignees.RemoveAll(a => a.UserId == userId);
            card.Version++;
        }

        db.Members.Remove(member);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> AddLabel(Guid boardId, LabelRequest request, AppDbContext db)
    {
        var (name, problem) = await CheckLabel(db, boardId, null, request);
        if (problem is not null)
        {
            return problem;
        }

        var label = new Label { BoardId = boardId, Name = name, Colour = request.Colour };
        db.Labels.Add(label);
        await db.SaveChangesAsync();
        return Results.Ok(new CreatedDto(label.Id));
    }

    private static async Task<IResult> UpdateLabel(Guid boardId, Guid labelId, LabelRequest request, AppDbContext db)
    {
        if (await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId) is not { } label)
        {
            return Results.NotFound();
        }

        var (name, problem) = await CheckLabel(db, boardId, labelId, request);
        if (problem is not null)
        {
            return problem;
        }

        label.Name = name;
        label.Colour = request.Colour;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    /// <summary>Labels are told apart by name, not by colour, so a name is used once on a board.</summary>
    private static async Task<(string Name, IResult? Problem)> CheckLabel(AppDbContext db, Guid boardId, Guid? self, LabelRequest request)
    {
        if (Required(request.Name, Limits.LabelName) is not { } name)
        {
            return ("", Invalid($"A label needs a name of at most {Limits.LabelName} characters."));
        }

        if (!Enum.IsDefined(request.Colour))
        {
            return ("", Invalid("Unknown colour."));
        }

        var lower = name.ToLower();
        var taken = await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != self && l.Name.ToLower() == lower);
        return (name, taken ? Invalid($"This board already has a label called {name}.") : null);
    }
}
