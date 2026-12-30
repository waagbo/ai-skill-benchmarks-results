using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using static TaskBoard.Web.Endpoints.BoardEndpoints;

namespace TaskBoard.Web.Endpoints;

public static class ListEndpoints
{
    public static void MapListEndpoints(this IEndpointRouteBuilder board)
    {
        var lists = board.MapGroup("/lists");

        lists.MapPost("", (Guid boardId, CreateListRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                if (TextRules.Require(request.Name, "A list name", Limits.ListName, out var name) is { } error)
                {
                    return error;
                }

                var positions = await db.Lists.Where(l => l.BoardId == boardId).Select(l => l.Position).ToListAsync();
                db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = Ordering.After(positions) });
                return null;
            }));

        lists.MapPut("/{listId:guid}", (Guid boardId, Guid listId, RenameListRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                if (TextRules.Require(request.Name, "A list name", Limits.ListName, out var name) is { } error)
                {
                    return error;
                }

                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
                if (list is null)
                {
                    return RuleError.NotFound("That list is not on this board.");
                }

                list.Name = name;
                return null;
            }));

        lists.MapPost("/{listId:guid}/move", (Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async _ =>
            {
                var all = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ThenBy(l => l.Id).ToListAsync();
                var list = all.Find(l => l.Id == listId);
                if (list is null)
                {
                    return RuleError.NotFound("That list is not on this board.");
                }

                Ordering.MoveList(all, list, request.Position);
                return null;
            }));
    }
}
