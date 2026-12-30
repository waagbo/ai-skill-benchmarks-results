using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Lists;

public static class ListEndpoints
{
    public static void MapLists(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", Create);
        board.MapPut("/lists/{listId:guid}", Rename);
        board.MapPost("/lists/{listId:guid}/move", Move);
    }

    private static async Task<IResult> Create(Guid boardId, CreateListRequest request, AppDbContext db, CancellationToken ct)
    {
        var name = Api.Required(request.Name, Limits.ListName, "The list name", out var error);
        if (error is not null)
        {
            return error;
        }

        var position = await db.Lists.CountAsync(l => l.BoardId == boardId, ct);
        var list = new BoardList { BoardId = boardId, Name = name, Position = position };
        db.Lists.Add(list);
        await db.SaveChangesAsync(ct);
        return Results.Ok(new ListDto(list.Id, list.Name, []));
    }

    private static async Task<IResult> Rename(
        Guid boardId, Guid listId, RenameListRequest request, AppDbContext db, CancellationToken ct)
    {
        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId, ct);
        if (list is null)
        {
            return Results.NotFound();
        }

        var name = Api.Required(request.Name, Limits.ListName, "The list name", out var error);
        if (error is not null)
        {
            return error;
        }

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> Move(
        Guid boardId, Guid listId, MoveListRequest request, AppDbContext db, CancellationToken ct)
    {
        var lists = await db.Lists.Where(l => l.BoardId == boardId).ToListAsync(ct);
        var list = lists.SingleOrDefault(l => l.Id == listId);
        if (list is null)
        {
            return Results.NotFound();
        }

        Positions.Place(lists, list, request.Position);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
