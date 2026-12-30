using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder api)
    {
        var boards = api.MapGroup("/boards");

        // The two routes without a board id. Everything else goes through BoardAccess.
        boards.MapGet("/", async (ClaimsPrincipal principal, AppDbContext db, CancellationToken cancellation) =>
        {
            var userId = principal.UserId();
            return await db.BoardMembers
                .Where(m => m.UserId == userId)
                .OrderBy(m => m.Board.CreatedAt)
                .Select(m => new BoardSummaryDto(m.BoardId, m.Board.Name))
                .ToListAsync(cancellation);
        });

        boards.MapPost("/", async (CreateBoardRequest request, ClaimsPrincipal principal, AppDbContext db,
            CancellationToken cancellation) =>
        {
            if (!Problems.TryText(request.Name, Limits.BoardName, out var name))
            {
                return Problems.Invalid($"A board needs a name of at most {Limits.BoardName} characters.");
            }

            var board = new Board { Name = name, CreatedAt = DateTimeOffset.UtcNow };
            board.Members.Add(new BoardMember { UserId = principal.UserId(), Role = BoardRole.Owner });
            db.Boards.Add(board);
            await db.SaveChangesAsync(cancellation);
            return Results.Created($"/api/boards/{board.Id}", new BoardSummaryDto(board.Id, board.Name));
        });

        var one = boards.MapGroup("/{boardId:guid}").RequireBoardMember();
        one.MapGet("/", GetBoard);
        one.MapListEndpoints();
        one.MapCardEndpoints();
        one.MapLabelEndpoints();
        one.MapMemberEndpoints();
    }

    private static async Task<BoardDto> GetBoard(Guid boardId, HttpContext http, AppDbContext db,
        CancellationToken cancellation)
    {
        var board = await db.Boards
            .AsNoTracking()
            .AsSplitQuery()
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees)
            .SingleAsync(b => b.Id == boardId, cancellation);

        var members = board.Members
            .OrderByDescending(m => m.Role)
            .ThenBy(m => m.User.DisplayName)
            .Select(m => new MemberDto(m.UserId, m.User.DisplayName, m.User.Email!, m.Role))
            .ToList();
        var memberOrder = members.OrderBy(m => m.Name).Select(m => m.UserId).ToList();

        return new BoardDto(
            board.Id,
            board.Name,
            http.RoleOnBoard(),
            members,
            board.Labels.OrderBy(l => l.Name).Select(l => new LabelDto(l.Id, l.Name, l.Color)).ToList(),
            board.Lists.OrderBy(l => l.Position).ThenBy(l => l.Id)
                .Select(list => new ListDto(list.Id, list.Name,
                    list.Cards.OrderBy(c => c.Position).ThenBy(c => c.Id)
                        .Select(c => new CardSummaryDto(
                            c.Id,
                            c.Title,
                            c.Description,
                            c.DueDate,
                            c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToList(),
                            c.Assignees.Select(a => a.UserId).OrderBy(memberOrder.IndexOf).ToList(),
                            c.Checklist.Count(i => i.Done),
                            c.Checklist.Count))
                        .ToList()))
                .ToList());
    }
}
