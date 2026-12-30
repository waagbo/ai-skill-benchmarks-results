using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class ListEndpoints
{
    public static void MapListEndpoints(this RouteGroupBuilder api)
    {
        var lists = api.MapGroup("/boards/{boardId:guid}/lists");
        lists.MapPost("/", AddAsync);
        lists.MapPut("/{listId:guid}/name", RenameAsync);
        lists.MapPost("/{listId:guid}/move", MoveAsync);
        lists.MapDelete("/{listId:guid}", RemoveAsync);
    }

    private static Task<IResult> AddAsync(
        Guid boardId, ListNameRequest request, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            if (TextRules.CheckListName(request.Name) is { } problem)
            {
                return Problems.Invalid(problem);
            }

            var list = new BoardList
            {
                Id = Guid.CreateVersion7(),
                BoardId = boardId,
                Name = request.Name.Trim(),
                Position = await NextPositionAsync(db, boardId, cancellation),
            };
            db.Lists.Add(list);
            return Results.Created((string?)null, new CreatedDto(list.Id));
        }, cancellation);

    // For names and order the last change wins, so these carry no version.
    private static Task<IResult> RenameAsync(
        Guid boardId,
        Guid listId,
        ListNameRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        ChangeListAsync(db, boardId, listId, user, list =>
        {
            if (TextRules.CheckListName(request.Name) is { } problem)
            {
                return Task.FromResult(Problems.Invalid(problem));
            }

            list.Name = request.Name.Trim();
            return Task.FromResult(Results.NoContent());
        }, cancellation);

    private static Task<IResult> MoveAsync(
        Guid boardId,
        Guid listId,
        MoveListRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        ChangeListAsync(db, boardId, listId, user, async list =>
        {
            var others = db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null);
            var neighbour = await (request.Right
                    ? others.Where(l => l.Position > list.Position).OrderBy(l => l.Position)
                    : others.Where(l => l.Position < list.Position).OrderByDescending(l => l.Position))
                .FirstOrDefaultAsync(cancellation);
            if (neighbour is not null)
            {
                (list.Position, neighbour.Position) = (neighbour.Position, list.Position);
            }

            return Results.NoContent();
        }, cancellation);

    private static Task<IResult> RemoveAsync(
        Guid boardId,
        Guid listId,
        ClaimsPrincipal user,
        AppDbContext db,
        TimeProvider time,
        CancellationToken cancellation) =>
        ChangeListAsync(db, boardId, listId, user, async list =>
        {
            if (await db.Cards.AnyAsync(c => c.ListId == listId && c.ArchivedAt == null, cancellation))
            {
                return Refusals.Conflict(
                    ErrorCodes.ListHasCards, "Move or remove the cards first: this list still has cards.");
            }

            list.RemovedAt = time.GetUtcNow();
            return Results.NoContent();
        }, cancellation);

    private static Task<IResult> ChangeListAsync(
        AppDbContext db,
        Guid boardId,
        Guid listId,
        ClaimsPrincipal user,
        Func<BoardList, Task<IResult>> change,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async _ =>
        {
            var (list, refusal) = await FindListAsync(db, boardId, listId, cancellation);
            return refusal ?? await change(list!);
        }, cancellation);

    /// <summary>A list of this board that is still on it, or else the refusal to answer with.</summary>
    public static async Task<(BoardList? List, IResult? Refusal)> FindListAsync(
        AppDbContext db, Guid boardId, Guid listId, CancellationToken cancellation)
    {
        var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == boardId, cancellation);
        return list switch
        {
            null => (null, Refusals.ListNotFound()),
            { RemovedAt: not null } => (null, Refusals.ListRemoved()),
            _ => (list, null),
        };
    }

    /// <summary>The place after the last list of a board.</summary>
    public static async Task<int> NextPositionAsync(AppDbContext db, Guid boardId, CancellationToken cancellation) =>
        (await db.Lists.Where(l => l.BoardId == boardId).MaxAsync(l => (int?)l.Position, cancellation) ?? -1) + 1;
}
