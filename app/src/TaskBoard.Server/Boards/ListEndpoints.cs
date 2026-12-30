using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

public static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", AddAsync);
        board.MapPut("/lists/{listId:guid}", RenameAsync);
        board.MapPut("/lists/{listId:guid}/position", MoveAsync);
    }

    private static Task<IResult> AddAsync(Guid boardId, NameRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Name, Limits.ListName, "name", "a name for the list", out var name) is { } invalid)
            {
                return invalid;
            }

            if (await db.Lists.CountAsync(l => l.BoardId == boardId) >= Limits.ListsPerBoard)
            {
                return Validation.Invalid("name", $"A board holds at most {Limits.ListsPerBoard} lists.");
            }

            var position = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position) + 1 ?? 0;
            var list = new BoardList { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Position = position };
            db.Lists.Add(list);
            await db.SaveChangesAsync();
            return Results.Ok(new ListDto(list.Id, list.Name, []));
        });

    private static Task<IResult> RenameAsync(Guid boardId, Guid listId, NameRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Name, Limits.ListName, "name", "a name for the list", out var name) is { } invalid)
            {
                return invalid;
            }

            var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId);
            if (list is null)
            {
                return Results.NotFound();
            }

            list.Name = name;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

    private static Task<IResult> MoveAsync(Guid boardId, Guid listId, MoveListRequest request, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync();
            var list = lists.SingleOrDefault(l => l.Id == listId);
            if (list is null)
            {
                return Results.NotFound();
            }

            Ordering.MoveToIndex(lists, list, request.Index);
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync();
            return Results.NoContent();
        });
}
