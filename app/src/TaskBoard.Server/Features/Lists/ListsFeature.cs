using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Lists;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Lists;

public sealed class ListsFeature : IFeature
{
    public void MapEndpoints(IEndpointRouteBuilder app)
    {
        app.MapPost(ApiRoutes.Lists, AddAsync);
        app.MapPut(ApiRoutes.OneList, RenameAsync);
        app.MapPost(ApiRoutes.ListMove, MoveAsync);
        app.MapDelete(ApiRoutes.OneList, RemoveAsync);
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddListRequest request, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        await db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            if (!NameRules.IsValid(request.Name))
            {
                return Results.BadRequest();
            }

            var last = await db.Lists.Where(list => list.BoardId == boardId)
                .MaxAsync(list => (int?)list.Position, cancel);
            var added = new CardList { BoardId = boardId, Name = request.Name.Trim(), Position = (last ?? -1) + 1 };
            db.Lists.Add(added);
            await db.SaveChangesAsync(cancel);
            return Results.Created((string?)null, new ListDetails(added.Id, added.Name, []));
        }, cancel);

    // The last change wins, so there is nothing to compare with.
    private static async Task<IResult> RenameAsync(
        Guid boardId, Guid listId, RenameListRequest request, ClaimsPrincipal principal, AppDbContext db,
        CancellationToken cancel)
    {
        if (!NameRules.IsValid(request.Name))
        {
            return Results.BadRequest();
        }

        var renamed = await db.Boards.VisibleTo(principal.GetUserId())
            .Where(board => board.Id == boardId)
            .SelectMany(board => board.Lists)
            .Where(list => list.Id == listId && !list.IsRemoved)
            .ExecuteUpdateAsync(list => list.SetProperty(l => l.Name, request.Name.Trim()), cancel);
        return renamed == 0 ? Results.NotFound() : Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(
        Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal principal, AppDbContext db,
        CancellationToken cancel) =>
        await db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            if (!Enum.IsDefined(request.Direction))
            {
                return Results.BadRequest();
            }

            var lists = await CurrentLists(db, boardId).ToListAsync(cancel);
            var from = lists.FindIndex(list => list.Id == listId);
            if (from < 0)
            {
                return Results.NotFound();
            }

            var to = from + (request.Direction == ListDirection.Left ? -1 : 1);
            if (to >= 0 && to < lists.Count)
            {
                (lists[from], lists[to]) = (lists[to], lists[from]);
                for (var i = 0; i < lists.Count; i++)
                {
                    lists[i].Position = i;
                }

                await db.SaveChangesAsync(cancel);
            }

            return Results.NoContent();
        }, cancel);

    // Marks the list, and takes part in the board's order so that no card can arrive while it is being removed.
    private static async Task<IResult> RemoveAsync(
        Guid boardId, Guid listId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        await db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var removed = await CurrentLists(db, boardId).SingleOrDefaultAsync(list => list.Id == listId, cancel);
            if (removed is null)
            {
                return Results.NotFound();
            }

            if (await db.Cards.AnyAsync(card => card.ListId == listId && !card.IsArchived, cancel))
            {
                return Results.Conflict();
            }

            removed.IsRemoved = true;
            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);

    /// <summary>The lists on the board, from left to right.</summary>
    private static IQueryable<CardList> CurrentLists(AppDbContext db, Guid boardId) =>
        db.Lists
            .Where(list => list.BoardId == boardId && !list.IsRemoved)
            .OrderBy(list => list.Position).ThenBy(list => list.Id);
}
