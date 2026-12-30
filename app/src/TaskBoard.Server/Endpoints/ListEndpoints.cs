using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using static TaskBoard.Server.Endpoints.EndpointHelpers;

namespace TaskBoard.Server.Endpoints;

public static class ListEndpoints
{
    public static void MapLists(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", async (Guid boardId, NameRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (await db.MembershipAsync(boardId, principal) is null)
            {
                return Results.NotFound();
            }

            if (Clean(request.Name, Limits.Name) is not { } name)
            {
                return InvalidName("A list name");
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.LockBoardAsync(boardId);
            var last = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position) ?? -1;
            db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = last + 1 });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        });

        api.MapPut("/lists/{listId:guid}", async (Guid listId, NameRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var list = await db.Lists.FindAsync(listId);
            if (list is null || await db.MembershipAsync(list.BoardId, principal) is null)
            {
                return Results.NotFound();
            }

            if (Clean(request.Name, Limits.Name) is not { } name)
            {
                return InvalidName("A list name");
            }

            list.Name = name;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        api.MapPost("/lists/{listId:guid}/move", async (Guid listId, MoveListRequest request, ClaimsPrincipal principal, AppDbContext db) =>
        {
            var boardId = await db.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync();
            if (boardId is null || await db.MembershipAsync(boardId.Value, principal) is null)
            {
                return Results.NotFound();
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.LockBoardAsync(boardId.Value);
            var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
            var list = lists.Single(l => l.Id == listId);
            lists.Remove(list);
            lists.Insert(Math.Clamp(request.Index, 0, lists.Count), list);
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        });
    }
}
