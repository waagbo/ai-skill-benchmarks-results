using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

public static class BoardEndpoints
{
    public static void MapBoards(this RouteGroupBuilder api)
    {
        api.MapGet("/boards", List);
        api.MapPost("/boards", Create);

        // A deleted board is hidden from the membership check, so these two check ownership themselves.
        api.MapGet("/deleted-boards", ListDeleted);
        api.MapPost("/deleted-boards/{boardId:guid}/restore", Restore);
    }

    /// <summary>Maps what a member can do with one board.</summary>
    public static void MapBoard(this RouteGroupBuilder board)
    {
        board.MapGet("/", Get);
        board.MapDelete("/", Delete).RequireBoardOwner();
    }

    private static async Task<IResult> List(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var boards = await db.BoardMembers
            .Where(m => m.UserId == userId && m.Board.DeletedAt == null)
            .OrderBy(m => m.Board.Name).ThenBy(m => m.Board.CreatedAt)
            .Select(m => new BoardSummaryDto(m.BoardId, m.Board.Name, m.Role))
            .ToListAsync(ct);
        return Results.Ok(boards);
    }

    private static async Task<IResult> Create(
        CreateBoardRequest request, ClaimsPrincipal user, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var name = Api.Required(request.Name, Limits.BoardName, "The board name", out var error);
        if (error is not null)
        {
            return error;
        }

        var board = new Board { Name = name, CreatedAt = time.GetUtcNow() };
        board.Members.Add(new BoardMember { UserId = user.UserId(), Role = BoardRole.Owner });
        db.Boards.Add(board);
        await db.SaveChangesAsync(ct);

        return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name, BoardRole.Owner));
    }

    private static async Task<IResult> Get(Guid boardId, HttpContext http, AppDbContext db, CancellationToken ct)
    {
        var name = await db.Boards.Where(b => b.Id == boardId).Select(b => b.Name).SingleAsync(ct);

        var members = await db.BoardMembers
            .Where(m => m.BoardId == boardId)
            .OrderBy(m => m.User.DisplayName)
            .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role))
            .ToListAsync(ct);

        var labels = await db.Labels
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Name)
            .Select(l => new LabelDto(l.Id, l.Name, l.Color))
            .ToListAsync(ct);

        var lists = await db.Lists
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Position)
            .Select(l => new
            {
                l.Id,
                l.Name,
                Cards = l.Cards
                    .Where(c => c.ArchivedAt == null)
                    .OrderBy(c => c.Position)
                    .Select(c => new
                    {
                        c.Id,
                        c.Title,
                        c.Description,
                        c.DueDate,
                        LabelIds = c.Labels.OrderBy(x => x.Position).Select(x => x.LabelId).ToList(),
                        AssigneeIds = c.Assignees.Select(a => a.UserId).ToList(),
                        Done = c.Checklist.Count(i => i.RemovedAt == null && i.IsDone),
                        Total = c.Checklist.Count(i => i.RemovedAt == null),
                    })
                    .ToList(),
            })
            .AsSplitQuery()
            .ToListAsync(ct);

        var listDtos = lists.Select(l => new ListDto(
            l.Id,
            l.Name,
            l.Cards.Select(c => new CardSummaryDto(
                c.Id,
                c.Title,
                c.Description,
                c.DueDate,
                c.LabelIds,
                Assignees(members, c.AssigneeIds),
                c.Done,
                c.Total)).ToList())).ToList();

        return Results.Ok(new BoardDto(boardId, name, http.BoardRole(), members, labels, listDtos));
    }

    /// <summary>The assignees who are still members, in the order of the member list.</summary>
    internal static List<Guid> Assignees(IEnumerable<MemberDto> members, IReadOnlyCollection<Guid> assigned) =>
        members.Where(m => assigned.Contains(m.Id)).Select(m => m.Id).ToList();

    private static async Task<IResult> Delete(Guid boardId, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var board = await db.Boards.SingleAsync(b => b.Id == boardId, ct);
        board.DeletedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static IQueryable<Board> DeletedBoardsOwnedBy(AppDbContext db, Guid userId) =>
        db.Boards.Where(b => b.DeletedAt != null
            && b.Members.Any(m => m.UserId == userId && m.Role == BoardRole.Owner));

    private static async Task<IResult> ListDeleted(ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var boards = await DeletedBoardsOwnedBy(db, user.UserId())
            .OrderByDescending(b => b.DeletedAt)
            .Select(b => new DeletedBoardDto(b.Id, b.Name, b.DeletedAt!.Value))
            .ToListAsync(ct);
        return Results.Ok(boards);
    }

    private static async Task<IResult> Restore(Guid boardId, ClaimsPrincipal user, AppDbContext db, CancellationToken ct)
    {
        var board = await DeletedBoardsOwnedBy(db, user.UserId()).SingleOrDefaultAsync(b => b.Id == boardId, ct);
        if (board is null)
        {
            return Results.NotFound();
        }

        board.DeletedAt = null;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
