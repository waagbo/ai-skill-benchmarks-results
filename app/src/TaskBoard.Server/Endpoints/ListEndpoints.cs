using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

internal static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", CreateListAsync);
        board.MapPut("/lists/{listId:guid}", RenameListAsync);
        board.MapPut("/lists/{listId:guid}/position", MoveListAsync);
    }

    private static async Task<IResult> CreateListAsync(
        Guid boardId,
        CreateListRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var last = await db.Lists.Where(l => l.BoardId == boardId)
            .MaxAsync(l => (int?)l.Position, cancellationToken);
        var list = new BoardList { BoardId = boardId, Name = request.Name.Trim(), Position = (last ?? -1) + 1 };
        db.Lists.Add(list);
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Created((string?)null, new ListDetails(list.Id, list.Name, []));
    }

    private static async Task<IResult> RenameListAsync(
        Guid boardId,
        Guid listId,
        RenameListRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var list = await db.Lists.SingleOrDefaultAsync(l => l.BoardId == boardId && l.Id == listId, cancellationToken);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        list.Name = request.Name.Trim();
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> MoveListAsync(
        Guid boardId,
        Guid listId,
        MoveListRequest request,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var lists = await db.Lists.Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Position).ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);
        var moved = lists.Find(l => l.Id == listId);
        if (moved is null)
        {
            return TypedResults.NotFound();
        }

        if (request.BeforeListId == listId)
        {
            return TypedResults.NoContent();
        }

        lists.Remove(moved);
        var index = request.BeforeListId is null ? lists.Count : lists.FindIndex(l => l.Id == request.BeforeListId);
        if (index < 0)
        {
            return Problems.Invalid("beforeListId", "The board has no such list.");
        }

        lists.Insert(index, moved);
        for (var position = 0; position < lists.Count; position++)
        {
            lists[position].Position = position;
        }

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
