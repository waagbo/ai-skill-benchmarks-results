using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Lists;

public static class ListEndpoints
{
    public static void MapLists(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", AddAsync);
        api.MapPut("/lists/{listId:guid}", RenameAsync);
        api.MapPost("/lists/{listId:guid}/move", MoveAsync);
        api.MapDelete("/lists/{listId:guid}", RemoveAsync);
    }

    private static ValidationProblem InvalidName() =>
        Validation.Problem(nameof(ListNameRequest.Name), "Enter a name of at most 200 characters.");

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> AddAsync(
        Guid boardId, ListNameRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.Name) is not { } name)
            return InvalidName();

        await using var transaction = await access.LockAsync(boardId, ct);
        if (!await access.Boards.AnyAsync(b => b.Id == boardId, ct))
            return TypedResults.NotFound();

        var last = await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position, ct);
        db.Lists.Add(new BoardList { BoardId = boardId, Name = name, Position = (last ?? -1) + 1 });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem>> RenameAsync(
        Guid listId, ListNameRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (TextRules.Required(request.Name, Limits.Name) is not { } name)
            return InvalidName();

        var list = await access.Lists.SingleOrDefaultAsync(l => l.Id == listId, ct);
        if (list is null)
            return TypedResults.NotFound();

        list.Name = name;
        await db.SaveChangesAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> MoveAsync(
        Guid listId, MoveListRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        var boardId = await access.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct);
        if (boardId is null)
            return TypedResults.NotFound();

        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var lists = await access.Lists.Where(l => l.BoardId == boardId).OrderBy(l => l.Position).ToListAsync(ct);
        var list = lists.SingleOrDefault(l => l.Id == listId);
        if (list is null)
            return TypedResults.NotFound();

        var ordered = Ordering.Place(lists, list, lists.IndexOf(list) + Math.Sign(request.Offset));
        for (var position = 0; position < ordered.Count; position++)
            ordered[position].Position = position;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RemoveAsync(
        Guid listId, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        var boardId = await access.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct);
        if (boardId is null)
            return TypedResults.NotFound();

        // The lock keeps a card from being added between the count and the removal.
        await using var transaction = await access.LockAsync(boardId.Value, ct);
        var list = await access.Lists.SingleOrDefaultAsync(l => l.Id == listId, ct);
        if (list is null)
            return TypedResults.NotFound();

        var cards = await db.Cards.CountAsync(c => c.ListId == listId && c.ArchivedAt == null, ct);
        if (!ListRules.CanRemove(cards))
        {
            return TypedResults.Problem(
                "The list has cards. Move or remove them first.", statusCode: StatusCodes.Status409Conflict);
        }

        list.RemovedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
