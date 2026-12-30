using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", ListBoards);
        api.MapPost("/boards", CreateBoard);

        var board = api.MapBoardGroup();
        board.MapGet("", GetBoard);
        board.MapDelete("", DeleteBoard);
        board.MapPost("/members", AddMember);
        board.MapDelete("/members/{userId:guid}", RemoveMember);
        board.MapPost("/labels", CreateLabel);
        board.MapPut("/labels/{labelId:guid}", RenameLabel);
    }

    private static async Task<IResult> ListBoards(ClaimsPrincipal user, AppDbContext db)
    {
        var userId = user.UserId();
        var boards = await db.Boards.AsNoTracking()
            .Where(b => b.DeletedAt == null && b.Members.Any(m => m.UserId == userId))
            .Include(b => b.Members).ThenInclude(m => m.User)
            .OrderBy(b => b.Name).ThenBy(b => b.CreatedAt)
            .ToListAsync();

        return Results.Ok(boards.Select(b => new BoardSummary(
            b.Id,
            b.Name,
            b.Members.Single(m => m.UserId == userId).Role,
            ToDtos(b.Members))).ToList());
    }

    private static async Task<IResult> CreateBoard(CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db)
    {
        if (!ApiResults.TryClean(request.Name, Limits.BoardName, out var name))
        {
            return ApiResults.Invalid($"Give the board a name of at most {Limits.BoardName} characters.");
        }

        var board = BoardFactory.Create(name, user.UserId());
        db.Boards.Add(board);
        await db.SaveChangesAsync();

        return Results.Created($"/api/boards/{board.Id}", new BoardSummary(board.Id, board.Name, BoardRole.Owner, []));
    }

    private static async Task<IResult> GetBoard(HttpContext http, AppDbContext db)
    {
        var context = http.Board();

        var board = await db.Boards.AsNoTracking()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists.OrderBy(l => l.Position))
                .ThenInclude(l => l.Cards.Where(c => c.ArchivedAt == null).OrderBy(c => c.Position))
                    .ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .Include(b => b.Lists).ThenInclude(l => l.Cards)
                .ThenInclude(c => c.Checklist.Where(i => i.RemovedAt == null))
            .AsSplitQuery()
            .SingleAsync(b => b.Id == context.BoardId);

        var memberIds = board.Members.Select(m => m.UserId).ToHashSet();

        var lists = board.Lists
            .OrderBy(l => l.Position).ThenBy(l => l.Id)
            .Select(l => new ListDto(l.Id, l.Name, [.. l.Cards
                .OrderBy(c => c.Position).ThenBy(c => c.Id)
                .Select(c => new CardSummary(
                    c.Id,
                    c.Title,
                    c.Description,
                    c.DueDate,
                    [.. c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId)],
                    [.. c.Assignees.Select(x => x.UserId).Where(memberIds.Contains)],
                    c.Checklist.Count(i => i.Done),
                    c.Checklist.Count))]))
            .ToList();

        return Results.Ok(new BoardDto(
            board.Id,
            board.Name,
            context.Role,
            ToDtos(board.Members),
            [.. board.Labels.OrderBy(l => l.Name, StringComparer.OrdinalIgnoreCase).Select(l => new LabelDto(l.Id, l.Name, l.Color))],
            lists));
    }

    private static async Task<IResult> DeleteBoard(HttpContext http, AppDbContext db)
    {
        var context = http.Board();
        if (context.Role != BoardRole.Owner)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        await db.Boards.Where(b => b.Id == context.BoardId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.DeletedAt, DateTimeOffset.UtcNow));

        return Results.NoContent();
    }

    private static async Task<IResult> AddMember(
        AddMemberRequest request, HttpContext http, AppDbContext db, UserManager<AppUser> users)
    {
        var context = http.Board();
        if (context.Role != BoardRole.Owner)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null)
        {
            return ApiResults.NotFound("There is no user with that email address.");
        }

        await using var transaction = await db.LockBoardAsync(context.BoardId);
        if (await db.BoardMembers.AnyAsync(m => m.BoardId == context.BoardId && m.UserId == user.Id))
        {
            return ApiResults.Conflict($"{user.Name} is already a member.");
        }

        db.BoardMembers.Add(new BoardMember { BoardId = context.BoardId, UserId = user.Id, Role = BoardRole.Member });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(new MemberDto(user.Id, user.Name, user.Email!, BoardRole.Member));
    }

    private static async Task<IResult> RemoveMember(Guid userId, HttpContext http, AppDbContext db)
    {
        var context = http.Board();
        if (context.Role != BoardRole.Owner)
        {
            return Results.StatusCode(StatusCodes.Status403Forbidden);
        }

        // Card assignments stay in the database. They are hidden while the user is not a member.
        var removed = await db.BoardMembers
            .Where(m => m.BoardId == context.BoardId && m.UserId == userId && m.Role != BoardRole.Owner)
            .ExecuteDeleteAsync();

        return removed == 1
            ? Results.NoContent()
            : ApiResults.Invalid("Only members other than the owner can be removed.");
    }

    private static async Task<IResult> CreateLabel(CreateLabelRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;
        if (!ApiResults.TryClean(request.Name, Limits.LabelName, out var name))
        {
            return ApiResults.Invalid($"Give the label a name of at most {Limits.LabelName} characters.");
        }

        if (!Enum.IsDefined(request.Color))
        {
            return ApiResults.Invalid("Choose one of the label colours.");
        }

        await using var transaction = await db.LockBoardAsync(boardId);
        if (await LabelNameTakenAsync(db, boardId, name, except: null))
        {
            return ApiResults.Conflict($"There is already a label called {name}.");
        }

        var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
        db.Labels.Add(label);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    private static async Task<IResult> RenameLabel(
        Guid labelId, RenameLabelRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;
        if (!ApiResults.TryClean(request.Name, Limits.LabelName, out var name))
        {
            return ApiResults.Invalid($"Give the label a name of at most {Limits.LabelName} characters.");
        }

        await using var transaction = await db.LockBoardAsync(boardId);
        var label = await db.Labels.SingleOrDefaultAsync(l => l.Id == labelId && l.BoardId == boardId);
        if (label is null)
        {
            return ApiResults.NotFound("That label does not exist.");
        }

        if (await LabelNameTakenAsync(db, boardId, name, except: labelId))
        {
            return ApiResults.Conflict($"There is already a label called {name}.");
        }

        label.Name = name;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
    }

    // Names are compared without case: they are how people tell labels apart without colour.
    private static Task<bool> LabelNameTakenAsync(AppDbContext db, Guid boardId, string name, Guid? except)
    {
        var lower = name.ToLower();
        return db.Labels.AnyAsync(l => l.BoardId == boardId && l.Id != except && l.Name.ToLower() == lower);
    }

    private static List<MemberDto> ToDtos(IEnumerable<BoardMember> members) =>
    [
        .. members
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.User.Name)
            .Select(m => new MemberDto(m.UserId, m.User.Name, m.User.Email!, m.Role)),
    ];
}
