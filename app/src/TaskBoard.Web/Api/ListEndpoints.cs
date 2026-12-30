using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class ListEndpoints
{
    private static string NameRule => $"A list name has 1 to {Limits.ListName} characters.";

    public static void MapLists(this IEndpointRouteBuilder api)
    {
        var lists = api.MapGroup("/boards/{boardId:guid}/lists");

        lists.MapPost("/", (Guid boardId, CreateListRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                if (Text.Name(request.Name, Limits.ListName) is not { } name || request.Id == Guid.Empty)
                {
                    return Refusals.Invalid(NameRule);
                }

                if (await db.Lists.FindAsync([request.Id], cancel) is { } existing)
                {
                    return existing.BoardId == board.Id ? null : Refusals.Invalid("That id is taken.");
                }

                var last = await db.Lists.Where(l => l.BoardId == board.Id).MaxAsync(l => (int?)l.Position, cancel) ?? -1;
                db.Lists.Add(new BoardList { Id = request.Id, BoardId = board.Id, Name = name, Position = last + 1 });
                return null;
            }, cancel));

        lists.MapPut("/{listId:guid}/name", (Guid boardId, Guid listId, RenameRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == board.Id, cancel);
                if (list is null)
                {
                    return Refusals.NotOnBoard();
                }

                if (list.RemovedAt is not null)
                {
                    return Refusals.ListRemoved();
                }

                if (Text.Name(request.Name, Limits.ListName) is not { } name)
                {
                    return Refusals.Invalid(NameRule);
                }

                if (list.Name != name && list.Name != request.ExpectedName)
                {
                    return Refusals.Conflict("name_changed", "Someone else has renamed this list.");
                }

                list.Name = name;
                return null;
            }, cancel));

        lists.MapPut("/{listId:guid}/position", (Guid boardId, Guid listId, MoveListRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                var all = await db.Lists.Where(l => l.BoardId == board.Id && l.RemovedAt == null).OrderBy(l => l.Position).ToListAsync(cancel);
                if (all.SingleOrDefault(l => l.Id == listId) is not { } list)
                {
                    return await db.Lists.AnyAsync(l => l.Id == listId && l.BoardId == board.Id, cancel) ? Refusals.ListRemoved() : Refusals.NotOnBoard();
                }

                all.Remove(list);
                all.Insert(Math.Clamp(request.Index, 0, all.Count), list);
                for (var i = 0; i < all.Count; i++)
                {
                    all[i].Position = i;
                }

                return null;
            }, cancel));

        lists.MapDelete("/{listId:guid}", (Guid boardId, Guid listId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, TimeProvider clock, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                var list = await db.Lists.SingleOrDefaultAsync(l => l.Id == listId && l.BoardId == board.Id, cancel);
                if (list is null)
                {
                    return Refusals.NotOnBoard();
                }

                // Archived cards do not count.
                if (await db.Cards.AnyAsync(c => c.ListId == list.Id && c.RemovedAt == null, cancel))
                {
                    return Refusals.Conflict("list_has_cards", "Move or remove the cards of this list first.");
                }

                list.RemovedAt ??= clock.GetUtcNow();
                return null;
            }, cancel));
    }
}
