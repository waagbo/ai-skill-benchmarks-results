using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class ListEndpoints
{
    private static readonly string BadName = $"A list needs a name of at most {Limits.ListName} characters.";

    public static void MapLists(this IEndpointRouteBuilder api)
    {
        var lists = api.MapGroup("/boards/{boardId:guid}/lists");

        lists.MapPost("/", (Guid boardId, ListNameRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                if (BoardChange.Name(request.Name, Limits.ListName) is not { } name)
                {
                    return BoardChange.Invalid(BadName);
                }

                var count = await db.Lists.CountAsync(l => l.BoardId == boardId);
                db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = count });
                return Results.NoContent();
            }));

        lists.MapPut("/{listId:guid}", (Guid boardId, Guid listId, ListNameRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                if (BoardChange.Name(request.Name, Limits.ListName) is not { } name)
                {
                    return BoardChange.Invalid(BadName);
                }

                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
                if (list is null)
                {
                    return Results.NotFound();
                }

                list.Name = name;
                return Results.NoContent();
            }));

        lists.MapPost("/{listId:guid}/move", (Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal user, AppDbContext db) =>
            db.ChangeBoardAsync(boardId, user, async _ =>
            {
                var all = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
                var list = all.SingleOrDefault(l => l.Id == listId);
                if (list is null)
                {
                    return Results.NotFound();
                }

                all.Remove(list);
                all.Insert(Math.Clamp(request.Index, 0, all.Count), list);
                BoardChange.Renumber(all, (l, i) => l.Position = i);
                return Results.NoContent();
            }));
    }
}
