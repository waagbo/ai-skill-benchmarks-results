using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Boards;

public static class ListEndpoints
{
    /// <param name="board">The group of <see cref="BoardAccess.MapBoard"/>.</param>
    public static void MapListApi(this RouteGroupBuilder board)
    {
        var lists = board.MapGroup("/lists");

        lists.MapPost("", async (
            HttpContext context, NewListRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (NewItem.RefuseWithoutId(request.Id) is { } noId)
            {
                return noId;
            }

            if (limits.Value.Accept(request.Name, "name", out var name) is { } refusal)
            {
                return refusal;
            }

            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var storedOn = await db.Lists
                    .Where(l => l.Id == request.Id)
                    .Select(l => (Guid?)l.BoardId)
                    .SingleOrDefaultAsync(cancel);
                if (storedOn is not null)
                {
                    return NewItem.Again(request.Id, here: storedOn == boardId);
                }

                var position = await BoardChange.NextPositionAsync(db.ListsOn(boardId), cancel);
                db.Lists.Add(new BoardList { Id = request.Id, BoardId = boardId, Name = name, Position = position });
                return NewItem.Made(request.Id);
            }, cancel);
        });

        // The last rename stays: a name has no version.
        lists.MapPut("/{listId:guid}", async (
            Guid listId, HttpContext context, NameRequest request, IOptions<Limits> limits, AppDbContext db,
            CancellationToken cancel) =>
        {
            if (limits.Value.Accept(request.Name, "name", out var name) is { } refusal)
            {
                return refusal;
            }

            var renamed = await db.ListsOn(context.Membership().BoardId)
                .Where(l => l.Id == listId)
                .ExecuteUpdateAsync(list => list.SetProperty(l => l.Name, name), cancel);
            return renamed == 0 ? NoSuchList() : Results.NoContent();
        });

        lists.MapPost("/{listId:guid}/move", (
            Guid listId, HttpContext context, MoveListRequest request, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var order = await db.ListsOn(boardId).InOrder().ToListAsync(cancel);
                var index = order.FindIndex(l => l.Id == listId);
                if (index < 0)
                {
                    return NoSuchList();
                }

                BoardChange.Renumber(Ordering.Place(order, order[index], index + Math.Sign(request.Offset)));
                return Results.NoContent();
            }, cancel);
        });

        lists.MapDelete("/{listId:guid}", (Guid listId, HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var list = await db.ListsOn(boardId).SingleOrDefaultAsync(l => l.Id == listId, cancel);
                if (list is null)
                {
                    return NoSuchList();
                }

                if (await db.CardsIn(listId).AnyAsync(cancel))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        detail: "This list still has cards. Move or remove them first.");
                }

                list.ArchivedAt = DateTimeOffset.UtcNow;
                return Results.NoContent();
            }, cancel);
        });
    }

    /// <summary>For a list that is removed, or that this board never had.</summary>
    public static IResult NoSuchList() => Results.Problem(
        statusCode: StatusCodes.Status404NotFound, detail: "This list is not on the board any more.");
}
