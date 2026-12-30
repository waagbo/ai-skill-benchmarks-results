using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", async (Guid boardId, CreateListRequest request, AppDbContext db,
            CancellationToken cancellation) =>
        {
            if (!Problems.TryText(request.Name, Limits.ListName, out var name))
            {
                return Invalid();
            }

            var last = await db.Lists.Where(l => l.BoardId == boardId)
                .MaxAsync(l => (int?)l.Position, cancellation);
            db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = (last ?? -1) + 1 });
            await db.SaveChangesAsync(cancellation);
            return Results.NoContent();
        });

        board.MapPut("/lists/{listId:guid}", async (Guid boardId, Guid listId, RenameListRequest request,
            AppDbContext db, CancellationToken cancellation) =>
        {
            if (!Problems.TryText(request.Name, Limits.ListName, out var name))
            {
                return Invalid();
            }

            var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId, cancellation);
            if (list is null)
            {
                return Problems.NotFound("That list is not on this board.");
            }

            list.Name = name;
            await db.SaveChangesAsync(cancellation);
            return Results.NoContent();
        });

        board.MapPut("/lists/{listId:guid}/position", async (Guid boardId, Guid listId, MoveListRequest request,
            AppDbContext db, CancellationToken cancellation) =>
        {
            var lists = await db.Lists.Where(l => l.BoardId == boardId)
                .OrderBy(l => l.Position).ThenBy(l => l.Id)
                .ToListAsync(cancellation);
            var list = lists.SingleOrDefault(l => l.Id == listId);
            if (list is null)
            {
                return Problems.NotFound("That list is not on this board.");
            }

            Ordering.PlaceAt(lists, list, request.Index);
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync(cancellation);
            return Results.NoContent();
        });
    }

    private static IResult Invalid() =>
        Problems.Invalid($"A list needs a name of at most {Limits.ListName} characters.");
}
