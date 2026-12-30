using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Common;

namespace TaskBoard.Api.Endpoints;

public static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder api)
    {
        var lists = api.MapGroup("/boards/{boardId:guid}/lists").AddEndpointFilter(RequireMember);

        lists.MapPost("/", async (NameRequest request, BoardAccess access, BoardDbContext db) =>
        {
            if (Clean(request.Name, Limits.Name) is not { } name) return Invalid($"Enter a name of at most {Limits.Name} characters.");
            var last = await db.Lists.Where(l => l.BoardId == access.BoardId).MaxAsync(l => (int?)l.Position) ?? -1;
            db.Lists.Add(new() { BoardId = access.BoardId, Name = name, Position = last + 1 });
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        lists.MapPut("/{listId:guid}", async (Guid listId, NameRequest request, BoardAccess access, BoardDbContext db) =>
        {
            if (Clean(request.Name, Limits.Name) is not { } name) return Invalid($"Enter a name of at most {Limits.Name} characters.");
            var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == access.BoardId);
            if (list is null) return Results.NotFound();
            list.Name = name;
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });

        lists.MapPost("/{listId:guid}/move", async (Guid listId, MoveListRequest request, BoardAccess access, BoardDbContext db) =>
        {
            var all = await db.Lists.Where(l => l.BoardId == access.BoardId).OrderBy(l => l.Position).ToListAsync();
            var list = all.SingleOrDefault(l => l.Id == listId);
            if (list is null) return Results.NotFound();
            all.Remove(list);
            all.Insert(Math.Clamp(request.Index, 0, all.Count), list);
            for (var i = 0; i < all.Count; i++) all[i].Position = i;
            await db.SaveChangesAsync();
            return Results.Ok(await db.LoadBoardAsync(access));
        });
    }
}
