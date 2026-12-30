using Microsoft.EntityFrameworkCore;
using TaskBoard.Api.Data;
using TaskBoard.Shared;
using static TaskBoard.Api.Endpoints.Validation;

namespace TaskBoard.Api.Endpoints;

public static class ListEndpoints
{
    public static void MapLists(this IEndpointRouteBuilder board)
    {
        board.MapPost("/lists", AddList);
        board.MapPut("/lists/{listId:guid}", RenameList);
        board.MapPost("/lists/{listId:guid}/move", MoveList);
    }

    private static IResult NoName() => Invalid($"A list needs a name of at most {Limits.Name} characters.");

    private static async Task<IResult> AddList(Guid boardId, NameRequest request, AppDbContext db)
    {
        if (Required(request.Name, Limits.Name) is not { } name)
        {
            return NoName();
        }

        var list = new BoardList { BoardId = boardId, Name = name, Position = await db.Lists.CountAsync(l => l.BoardId == boardId) };
        db.Lists.Add(list);
        await db.SaveChangesAsync();
        return Results.Ok(new CreatedDto(list.Id));
    }

    private static async Task<IResult> RenameList(Guid boardId, Guid listId, NameRequest request, AppDbContext db)
    {
        if (Required(request.Name, Limits.Name) is not { } name)
        {
            return NoName();
        }

        if (await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId) is not { } list)
        {
            return Results.NotFound();
        }

        list.Name = name;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> MoveList(Guid boardId, Guid listId, MoveListRequest request, AppDbContext db)
    {
        var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
        if (lists.SingleOrDefault(l => l.Id == listId) is not { } list)
        {
            return Results.NotFound();
        }

        Place(lists, list, request.Index, (l, position) => l.Position = position);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
