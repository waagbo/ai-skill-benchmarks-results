using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class ListEndpoints
{
    public static void MapLists(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", async (
            Guid boardId, CreateListRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindRoleAsync(boardId, user, cancellation) is null)
            {
                return Results.NotFound();
            }

            if (!Validation.TryClean(request.Name, Limits.ListName, out var name))
            {
                return InvalidName();
            }

            await using var transaction = await db.LockBoardAsync(boardId, cancellation);
            var last = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position, cancellation);
            var list = new BoardList { BoardId = boardId, Name = name, Position = (last ?? -1) + 1 };
            db.Lists.Add(list);
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);

            return Results.Created((string?)null, new { list.Id });
        });

        api.MapPut("/lists/{listId:guid}", async (
            Guid listId, RenameListRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindBoardOfListAsync(listId, user, cancellation) is null)
            {
                return Results.NotFound();
            }

            if (!Validation.TryClean(request.Name, Limits.ListName, out var name))
            {
                return InvalidName();
            }

            await db.Lists.Where(l => l.Id == listId)
                .ExecuteUpdateAsync(set => set.SetProperty(l => l.Name, name), cancellation);
            return Results.NoContent();
        });

        api.MapPost("/lists/{listId:guid}/move", async (
            Guid listId, MoveListRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindBoardOfListAsync(listId, user, cancellation) is not { } boardId)
            {
                return Results.NotFound();
            }

            await using var transaction = await db.LockBoardAsync(boardId, cancellation);
            var lists = await db.Lists.Where(l => l.BoardId == boardId)
                .OrderBy(l => l.Position).ThenBy(l => l.Id)
                .ToListAsync(cancellation);
            var moved = lists.Single(l => l.Id == listId);
            lists.Remove(moved);
            lists.Insert(Math.Clamp(request.Index, 0, lists.Count), moved);
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Results.NoContent();
        });
    }

    private static IResult InvalidName() =>
        Validation.Invalid("name", $"Enter a name of at most {Limits.ListName} characters.");
}
