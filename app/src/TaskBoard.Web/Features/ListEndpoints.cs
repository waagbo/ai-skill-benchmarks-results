using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

public static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder api)
    {
        var lists = api.MapBoardGroup().MapGroup("/lists");
        lists.MapPost("", Create);
        lists.MapPut("/{listId:guid}", Rename);
        lists.MapPost("/{listId:guid}/move", Move);
    }

    private static async Task<IResult> Create(CreateListRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;
        if (!ApiResults.TryClean(request.Name, Limits.ListName, out var name))
        {
            return ApiResults.Invalid($"Give the list a name of at most {Limits.ListName} characters.");
        }

        await using var transaction = await db.LockBoardAsync(boardId);
        var last = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position) ?? -1;
        var list = new BoardList { BoardId = boardId, Name = name, Position = last + 1 };
        db.Lists.Add(list);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Ok(new ListDto(list.Id, list.Name, []));
    }

    private static async Task<IResult> Rename(Guid listId, RenameListRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;
        if (!ApiResults.TryClean(request.Name, Limits.ListName, out var name))
        {
            return ApiResults.Invalid($"Give the list a name of at most {Limits.ListName} characters.");
        }

        var changed = await db.Lists
            .Where(l => l.Id == listId && l.BoardId == boardId)
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.Name, name));

        return changed == 1 ? Results.NoContent() : ApiResults.NotFound("That list does not exist.");
    }

    private static async Task<IResult> Move(Guid listId, MoveListRequest request, HttpContext http, AppDbContext db)
    {
        var boardId = http.Board().BoardId;

        await using var transaction = await db.LockBoardAsync(boardId);
        var lists = await db.Lists
            .Where(l => l.BoardId == boardId)
            .OrderBy(l => l.Position).ThenBy(l => l.Id)
            .ToListAsync();

        var list = lists.SingleOrDefault(l => l.Id == listId);
        if (list is null)
        {
            return ApiResults.NotFound("That list does not exist.");
        }

        lists.Remove(list);
        lists.Insert(Math.Clamp(request.Position, 0, lists.Count), list);
        for (var i = 0; i < lists.Count; i++)
        {
            lists[i].Position = i;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }
}
