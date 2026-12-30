using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class ListEndpoints
{
    private static IResult Gone => Problems.NotFound("This list was removed");

    public static void MapListEndpoints(this IEndpointRouteBuilder board)
    {
        board.MapPost("/lists", (Guid boardId, NameRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (Input.Required(request.Name, Limits.Name, "A list name", out var name) is { } invalid)
                {
                    return invalid;
                }

                var last = await Open(db, boardId).MaxAsync(l => (int?)l.Position) ?? -1;
                db.Lists.Add(new BoardList { Id = Guid.CreateVersion7(), BoardId = boardId, Name = name, Position = last + 1 });
                return Results.NoContent();
            }));

        board.MapPut("/lists/{listId:guid}", (Guid boardId, Guid listId, NameRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (Input.Required(request.Name, Limits.Name, "A list name", out var name) is { } invalid)
                {
                    return invalid;
                }

                if (await Open(db, boardId).SingleOrDefaultAsync(l => l.Id == listId) is not { } list)
                {
                    return Gone;
                }

                list.Name = name;
                return Results.NoContent();
            }));

        board.MapPost("/lists/{listId:guid}/move", (Guid boardId, Guid listId, MoveListRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (request.Offset is not (-1 or 1))
                {
                    return Problems.Invalid("A list moves one place left or right.");
                }

                var lists = await Open(db, boardId).OrderBy(l => l.Position).ToListAsync();
                var from = lists.FindIndex(l => l.Id == listId);
                if (from < 0)
                {
                    return Gone;
                }

                var to = from + request.Offset;
                if (to >= 0 && to < lists.Count)
                {
                    (lists[from].Position, lists[to].Position) = (lists[to].Position, lists[from].Position);
                }

                return Results.NoContent();
            }));

        board.MapDelete("/lists/{listId:guid}", (Guid boardId, Guid listId, BoardAccess access, AppDbContext db, TimeProvider clock) =>
            access.Change(boardId, async _ =>
            {
                if (await Open(db, boardId).SingleOrDefaultAsync(l => l.Id == listId) is not { } list)
                {
                    return Gone;
                }

                if (await db.Cards.AnyAsync(c => c.ListId == listId && c.ArchivedAt == null))
                {
                    return Problems.Conflict("Only a list without cards can be removed.");
                }

                list.RemovedAt = clock.GetUtcNow();
                return Results.NoContent();
            }));

        board.MapPost("/lists/{listId:guid}/cards", (Guid boardId, Guid listId, TitleRequest request, BoardAccess access, AppDbContext db) =>
            access.Change(boardId, async _ =>
            {
                if (Input.Required(request.Title, Limits.Title, "A card title", out var title) is { } invalid)
                {
                    return invalid;
                }

                if (!await Open(db, boardId).AnyAsync(l => l.Id == listId))
                {
                    return Gone;
                }

                db.Cards.Add(new Card
                {
                    Id = Guid.CreateVersion7(),
                    BoardId = boardId,
                    ListId = listId,
                    Title = title,
                    Position = await CardEndpoints.Bottom(db, listId),
                });
                return Results.NoContent();
            }));
    }

    /// <summary>The lists of a board that have not been removed.</summary>
    public static IQueryable<BoardList> Open(AppDbContext db, Guid boardId) =>
        db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null);
}
