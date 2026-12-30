using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Lists;

internal static class ListEndpoints
{
    private static readonly string NameRule = $"A list needs a name of at most {TextLimits.ListName} characters.";

    public static void MapLists(this IEndpointRouteBuilder api)
    {
        var lists = api.MapGroup("/boards/{boardId:guid}/lists");
        lists.MapPost("", AddAsync);
        lists.MapPut("/{listId:guid}", RenameAsync);
        lists.MapPost("/{listId:guid}/move", MoveAsync);
        lists.MapDelete("/{listId:guid}", RemoveAsync);
    }

    /// <summary>The lists that are on the board, in order.</summary>
    private static IQueryable<BoardList> OnBoard(this IQueryable<BoardList> lists, Guid boardId) =>
        lists.Where(l => l.BoardId == boardId && l.RemovedAt == null).OrderBy(l => l.Position);

    private static async Task<Results<Created<ListDto>, NotFound, ProblemHttpResult>> AddAsync(
        Guid boardId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();
        if (TextRules.Required(request.Name, TextLimits.ListName) is not { } name)
            return Problems.Invalid(NameRule);

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var positions = await db.Lists.OnBoard(boardId).Select(l => l.Position).ToListAsync(ct);
        var list = new BoardList
        {
            Id = Guid.CreateVersion7(),
            BoardId = boardId,
            Name = name,
            Position = Ordering.NextPosition(positions),
        };
        db.Lists.Add(list);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.Created($"/api/boards/{boardId}/lists/{list.Id}", new ListDto(list.Id, list.Name, []));
    }

    /// <summary>For names the last write wins, so there is no version to check.</summary>
    private static async Task<Results<Ok, NotFound, ProblemHttpResult>> RenameAsync(
        Guid boardId, Guid listId, ListNameRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();
        if (TextRules.Required(request.Name, TextLimits.ListName) is not { } name)
            return Problems.Invalid(NameRule);

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var renamed = await db.Lists.OnBoard(boardId).Where(l => l.Id == listId)
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.Name, name), ct);
        await transaction.CommitAsync(ct);
        return renamed == 0 ? TypedResults.NotFound() : TypedResults.Ok();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> MoveAsync(
        Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();
        if (request.Offset is not (-1 or 1))
            return Problems.Invalid("A list moves one step left or right.");

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var lists = await db.Lists.OnBoard(boardId).ToListAsync(ct);
        var moved = lists.SingleOrDefault(l => l.Id == listId);
        if (moved is null)
            return TypedResults.NotFound();

        var order = Ordering.Shift(lists, moved, request.Offset);
        for (var position = 0; position < order.Count; position++)
            order[position].Position = position;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.NoContent();
    }

    /// <summary>Hides an empty list. The row stays.</summary>
    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RemoveAsync(
        Guid boardId, Guid listId, ClaimsPrincipal user, BoardDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        // The lock keeps a card from arriving between the check and the removal.
        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var list = await db.Lists.OnBoard(boardId).SingleOrDefaultAsync(l => l.Id == listId, ct);
        if (list is null)
            return TypedResults.NotFound();
        if (await db.Cards.AnyAsync(c => c.ListId == listId && c.ArchivedAt == null, ct))
            return Problems.Conflict(ListMessages.HasCards);

        list.RemovedAt = clock.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.NoContent();
    }
}
