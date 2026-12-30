using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class ListEndpoints
{
    public static void MapLists(this RouteGroupBuilder board)
    {
        board.MapPost("/lists", async (
            Guid boardId, CreateListRequest request, AppDbContext db, CancellationToken ct) =>
        {
            if (!Api.TryText(request.Name, Limits.ListName, out var name))
            {
                return Api.TextRequired("A list name", Limits.ListName);
            }

            await using var transaction = await db.LockBoardAsync(boardId, ct);
            var position = await db.Lists.CountAsync(l => l.BoardId == boardId, ct);
            var list = new BoardList { BoardId = boardId, Name = name, Position = position };
            db.Lists.Add(list);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.Created((string?)null, new CreatedDto(list.Id));
        });

        board.MapPut("/lists/{listId:guid}", async (
            Guid boardId, Guid listId, RenameListRequest request, AppDbContext db, CancellationToken ct) =>
        {
            if (!Api.TryText(request.Name, Limits.ListName, out var name))
            {
                return Api.TextRequired("A list name", Limits.ListName);
            }

            var updated = await db.Lists
                .Where(l => l.Id == listId && l.BoardId == boardId)
                .ExecuteUpdateAsync(set => set.SetProperty(l => l.Name, name), ct);

            return updated == 0 ? Results.NotFound() : Results.NoContent();
        });

        board.MapPost("/lists/{listId:guid}/move", async (
            Guid boardId, Guid listId, MoveListRequest request, AppDbContext db, CancellationToken ct) =>
        {
            await using var transaction = await db.LockBoardAsync(boardId, ct);
            var lists = await db.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync(ct);
            var list = lists.Find(l => l.Id == listId);
            if (list is null)
            {
                return Results.NotFound();
            }

            lists.Remove(list);
            lists.Insert(Math.Clamp(request.Position, 0, lists.Count), list);
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return Results.NoContent();
        });
    }
}
