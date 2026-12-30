using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Lists;

internal static class ListEndpoints
{
    public static void MapLists(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", AddAsync);
        api.MapPut("/lists/{listId:guid}", RenameAsync);
        api.MapPost("/lists/{listId:guid}/move", MoveAsync);
        api.MapDelete("/lists/{listId:guid}", RemoveAsync);
    }

    private static async Task<Results<Created<ListDto>, NotFound, ProblemHttpResult>> AddAsync(
        Guid boardId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        await using var board = await db.LockBoardAsync(boardId, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Clean(request.Name, Limits.ListName) is not { } name)
        {
            return InvalidName();
        }

        var lists = await ListsOfAsync(db, boardId, cancellationToken);
        var list = new BoardList { BoardId = boardId, Name = name };
        Ordering.Place(lists, list, null);
        db.Lists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.Created($"/api/lists/{list.Id}", new ListDto(list.Id, list.Name, []));
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RenameAsync(
        Guid listId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        await using var board = await LockBoardOfListAsync(db, listId, user, cancellationToken);
        if (board is null || await FindAsync(db, listId, cancellationToken) is not { } list)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Clean(request.Name, Limits.ListName) is not { } name)
        {
            return InvalidName();
        }

        list.Name = name;
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound>> MoveAsync(
        Guid listId, MoveListRequest request, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        await using var board = await LockBoardOfListAsync(db, listId, user, cancellationToken);
        if (board is null || await FindAsync(db, listId, cancellationToken) is not { } list)
        {
            return TypedResults.NotFound();
        }

        var lists = await ListsOfAsync(db, list.BoardId, cancellationToken);
        Ordering.Shift(lists, list, request.Offset);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RemoveAsync(
        Guid listId, ClaimsPrincipal user, BoardDbContext db, TimeProvider time,
        CancellationToken cancellationToken)
    {
        await using var board = await LockBoardOfListAsync(db, listId, user, cancellationToken);
        if (board is null || await FindAsync(db, listId, cancellationToken) is not { } list)
        {
            return TypedResults.NotFound();
        }

        var cards = await db.Cards.Where(c => c.ListId == listId).ToListAsync(cancellationToken);
        if (!ListRules.CanRemove(cards))
        {
            return Problems.Conflict("Move or remove the cards in this list first.");
        }

        list.RemovedAt = time.GetUtcNow();
        var remaining = await ListsOfAsync(db, list.BoardId, cancellationToken);
        remaining.Remove(list);
        Ordering.Renumber(remaining);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<BoardLock?> LockBoardOfListAsync(
        BoardDbContext db, Guid listId, ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var boardId = await db.Lists.Where(l => l.Id == listId).Select(l => (Guid?)l.BoardId)
            .SingleOrDefaultAsync(cancellationToken);
        return boardId is null ? null : await db.LockBoardAsync(boardId.Value, user.Id(), cancellationToken);
    }

    private static Task<BoardList?> FindAsync(BoardDbContext db, Guid listId, CancellationToken cancellationToken) =>
        db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.RemovedAt == null, cancellationToken);

    private static Task<List<BoardList>> ListsOfAsync(
        BoardDbContext db, Guid boardId, CancellationToken cancellationToken) =>
        db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null)
            .OrderBy(l => l.Position).ThenBy(l => l.Id)
            .ToListAsync(cancellationToken);

    private static ProblemHttpResult InvalidName() =>
        Problems.Invalid($"A list name has 1 to {Limits.ListName} characters.");
}
