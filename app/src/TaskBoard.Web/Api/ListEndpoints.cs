using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class ListEndpoints
{
    public static void MapLists(this IEndpointRouteBuilder board)
    {
        var lists = board.MapGroup("/lists");

        lists.MapPost("/", async (Guid boardId, CreateListRequest request, AppDbContext db, HttpContext http) =>
        {
            if (!Input.TryClean(request.Name, Limits.ListName, out var name))
            {
                return Input.Invalid("A list name", Limits.ListName);
            }

            var position = await db.Lists.CountAsync(l => l.BoardId == boardId);
            db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = position });
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });

        lists.MapPut("/{listId:guid}", async (
            Guid boardId, Guid listId, RenameListRequest request, AppDbContext db, HttpContext http) =>
        {
            if (!Input.TryClean(request.Name, Limits.ListName, out var name))
            {
                return Input.Invalid("A list name", Limits.ListName);
            }

            var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
            if (list is null)
            {
                return NoSuchList();
            }

            list.Name = name;
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });

        lists.MapPost("/{listId:guid}/move", async (
            Guid boardId, Guid listId, MoveListRequest request, AppDbContext db, HttpContext http) =>
        {
            var all = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
            var list = all.SingleOrDefault(l => l.Id == listId);
            if (list is null)
            {
                return NoSuchList();
            }

            all.Remove(list);
            all.Insert(Math.Clamp(request.Position, 0, all.Count), list);
            Ordering.Renumber(all);
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });
    }

    internal static IResult NoSuchList() => ApiResults.NotFound("The board has no such list.");
}
