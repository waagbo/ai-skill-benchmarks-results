using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class ListEndpoints
{
    /// <param name="board">The <c>/boards/{boardId}</c> group, which already checks membership.</param>
    public static void MapLists(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", CreateAsync);
        board.MapPut("/lists/{listId:guid}", RenameAsync);
        board.MapPost("/lists/{listId:guid}/move", MoveAsync);
    }

    private static async Task<IResult> CreateAsync(
        Guid boardId, CreateListRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Validation.Required(request.Name, Limits.ListName, "Name", out var name, out var error))
        {
            return error;
        }

        var position = await db.Lists.CountAsync(l => l.BoardId == boardId, ct);
        db.Lists.Add(new BoardList { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Position = position });

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> RenameAsync(
        Guid boardId, Guid listId, RenameListRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Validation.Required(request.Name, Limits.ListName, "Name", out var name, out var error))
        {
            return error;
        }

        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId, ct);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        list.Name = name;

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid listId, MoveListRequest request, AppDbContext db, CancellationToken ct)
    {
        var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync(ct);
        var list = lists.Find(l => l.Id == listId);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        // Relative to where the list is now, which may not be where the sender last saw it.
        var index = Math.Clamp((long)list.Position + request.Offset, 0, lists.Count - 1);
        lists.Remove(list);
        lists.Insert((int)index, list);
        for (var i = 0; i < lists.Count; i++)
        {
            lists[i].Position = i;
        }

        return await db.CommitAndReturnBoardAsync(boardId, ct);
    }
}
