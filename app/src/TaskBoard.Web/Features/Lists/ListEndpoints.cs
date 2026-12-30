using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Lists;

public static class ListEndpoints
{
    /// <param name="board">The group behind the membership check.</param>
    public static void MapLists(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", AddAsync);
        board.MapPut("/lists/{listId:guid}", RenameAsync);
        board.MapPut("/lists/{listId:guid}/position", ShiftAsync);
        board.MapDelete("/lists/{listId:guid}", RemoveAsync);
    }

    private static Task<List<BoardList>> ListsAsync(AppDbContext db, Guid boardId, CancellationToken ct) =>
        db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null).OrderBy(l => l.Position).ToListAsync(ct);

    private static void Renumber(List<BoardList> lists)
    {
        for (var i = 0; i < lists.Count; i++)
            lists[i].Position = i;
    }

    private static async Task<IResult> RenameAsync(
        Guid boardId, Guid listId, NameRequest request, AppDbContext db, CancellationToken ct)
    {
        var list = (await ListsAsync(db, boardId, ct)).SingleOrDefault(l => l.Id == listId);
        if (list is null)
            return Results.NotFound();
        if (!Text.TryClean(request.Name, Text.NameLength, out var name))
            return Refuse.Invalid("Enter a name of 1 to 100 characters.");

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> ShiftAsync(
        Guid boardId, Guid listId, ShiftListRequest request, AppDbContext db, CancellationToken ct)
    {
        var lists = await ListsAsync(db, boardId, ct);
        var from = lists.FindIndex(l => l.Id == listId);
        if (from < 0)
            return Results.NotFound();

        var list = lists[from];
        lists.RemoveAt(from);
        lists.Insert(Math.Clamp(from + Math.Sign(request.Offset), 0, lists.Count), list);
        Renumber(lists);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, Guid listId, AppDbContext db, CancellationToken ct)
    {
        var lists = await ListsAsync(db, boardId, ct);
        var list = lists.SingleOrDefault(l => l.Id == listId);
        if (list is null)
            return Results.NotFound();
        if (!ListRules.MayBeRemoved(await db.Cards.Where(c => c.ListId == listId).ToListAsync(ct)))
            return Refuse.Conflict("A list can only be removed when it has no cards. Move or remove its cards first.");

        list.RemovedAt = DateTimeOffset.UtcNow;
        lists.Remove(list);
        Renumber(lists);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> AddAsync(Guid boardId, NameRequest request, AppDbContext db, CancellationToken ct)
    {
        if (!Text.TryClean(request.Name, Text.NameLength, out var name))
            return Refuse.Invalid("Enter a name of 1 to 100 characters.");

        var position = await db.Lists.CountAsync(l => l.BoardId == boardId && l.RemovedAt == null, ct);
        db.Lists.Add(new() { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Position = position });
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
