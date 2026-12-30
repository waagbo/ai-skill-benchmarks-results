using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Lists;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Lists;

/// <summary>Adding, renaming, reordering and removing a Board's Lists.</summary>
internal sealed class ListEndpoints : IEndpointModule
{
    private static readonly UniqueName ListName = new("list", Limits.ListName);

    public void Map(ApiRoutes routes)
    {
        routes.Board.MapPost("/lists", Add);
        routes.Board.MapPut("/lists/{listId:guid}", Rename);
        routes.Board.MapPost("/lists/{listId:guid}/move", Move);
        routes.Board.MapDelete("/lists/{listId:guid}", Remove);
    }

    // In turn, so that two Lists added at once do not get the same Position.
    private static Task<IResult> Add(ListNameRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => AddInTurnAsync(request, member, db));

    private static async Task<IResult> AddInTurnAsync(ListNameRequest request, BoardMember member, AppDbContext db)
    {
        if (!ListName.TryNormalize(request.Name, out var name, out var refusal))
        {
            return refusal;
        }

        if (await IsTakenAsync(db, member.BoardId, name, except: null))
        {
            return ListName.Taken(name);
        }

        var last = await db.ListsOn(member.BoardId).MaxAsync(l => (int?)l.Position);
        var list = new BoardList { BoardId = member.BoardId, Name = name, Position = (last ?? -1) + 1 };
        db.Lists.Add(list);
        return await ListName.SaveAsync(db, name)
            ?? Results.Created((string?)null, new ListDto(list.Id, list.Name, []));
    }

    private static async Task<IResult> Rename(Guid listId, ListNameRequest request, BoardMember member, AppDbContext db)
    {
        if (!ListName.TryNormalize(request.Name, out var name, out var refusal))
        {
            return refusal;
        }

        var list = await db.ListsOn(member.BoardId).SingleOrDefaultAsync(l => l.Id == listId);
        if (list is null)
        {
            return Results.NotFound();
        }

        if (await IsTakenAsync(db, member.BoardId, name, except: listId))
        {
            return ListName.Taken(name);
        }

        list.Name = name;
        return await ListName.SaveAsync(db, name) ?? Results.NoContent();
    }

    // In turn, so that each move starts from the order the one before it left.
    private static Task<IResult> Move(Guid listId, MoveListRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => MoveInTurnAsync(listId, request, member, db));

    private static async Task<IResult> MoveInTurnAsync(Guid listId, MoveListRequest request, BoardMember member, AppDbContext db)
    {
        if (!Enum.IsDefined(request.Direction))
        {
            return Refusals.Invalid("direction", "A list moves left or right.");
        }

        var lists = await db.ListsOn(member.BoardId).OrderBy(l => l.Position).ThenBy(l => l.Id).ToListAsync();
        var from = lists.FindIndex(l => l.Id == listId);
        if (from < 0)
        {
            return Results.NotFound();
        }

        var to = from + (request.Direction == ListDirection.Left ? -1 : 1);
        if (to >= 0 && to < lists.Count)
        {
            (lists[from], lists[to]) = (lists[to], lists[from]);

            // Renumbering all of them also separates any two that share a Position.
            for (var i = 0; i < lists.Count; i++)
            {
                lists[i].Position = i;
            }

            await db.SaveChangesAsync();
        }

        return Results.NoContent();
    }

    // In turn with the writes that put a Card into a List, so that none arrives between the check and the removal.
    private static Task<IResult> Remove(Guid listId, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => RemoveInTurnAsync(listId, member, db));

    private static async Task<IResult> RemoveInTurnAsync(Guid listId, BoardMember member, AppDbContext db)
    {
        var list = await db.ListsOn(member.BoardId).SingleOrDefaultAsync(l => l.Id == listId);
        if (list is null)
        {
            return Results.NotFound();
        }

        // Archived Cards are off the Board, so they do not hold a List there.
        if (await db.Cards.AnyAsync(c => c.ListId == listId && !c.IsArchived))
        {
            return Results.Problem(
                $"\"{list.Name}\" still has cards. Move or remove them before you remove the list.",
                statusCode: StatusCodes.Status409Conflict);
        }

        list.IsRemoved = true;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static Task<bool> IsTakenAsync(AppDbContext db, Guid boardId, string name, Guid? except) =>
        db.ListsOn(boardId).AnyAsync(l => l.Id != except && l.Name.ToLower() == name.ToLower());
}
