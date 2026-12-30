using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

public sealed class ListEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var lists = api.MapBoard().MapGroup("/lists");
        lists.MapPost("", AddList);
        lists.MapPut("/{listId:guid}", RenameList);
        lists.MapPost("/{listId:guid}/move", MoveList);
        lists.MapDelete("/{listId:guid}", RemoveList);
    }

    private static async Task<IResult> AddList(Guid boardId, AddListRequest request, AppDbContext db)
    {
        var (name, refused) = Names.Check(request.Name, AddListRequest.NameMaxLength, "List");
        if (refused is not null)
            return refused;

        await using var transaction = await db.LockBoardAsync(boardId);
        var taken = await db.ListsOf(boardId).Select(l => l.Position).ToListAsync();
        var list = new BoardList { BoardId = boardId, Name = name, Position = ListPlacement.Last(taken) };
        db.Lists.Add(list);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.Created((string?)null, new BoardListDto(list.Id, list.Name));
    }

    private static async Task<IResult> RenameList(
        Guid boardId, Guid listId, RenameListRequest request, AppDbContext db)
    {
        var (name, refused) = Names.Check(request.Name, AddListRequest.NameMaxLength, "List");
        if (refused is not null)
            return refused;

        var list = await db.ListsOf(boardId).SingleOrDefaultAsync(l => l.Id == listId);
        if (list is null)
            return Results.NotFound();

        list.Name = name;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> MoveList(Guid boardId, Guid listId, MoveListRequest request, AppDbContext db)
    {
        if (!Enum.IsDefined(request.Direction))
            return Refuse.BadRequest("A List moves left or right.");

        await using var transaction = await db.LockBoardAsync(boardId);
        var lists = await db.ListsOf(boardId).ToListAsync();
        var index = lists.FindIndex(l => l.Id == listId);
        if (index < 0)
            return Results.NotFound();

        var order = ListPlacement.Move(lists, index, request.Direction);
        for (var position = 0; position < order.Count; position++)
            order[position].Position = position;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveList(Guid boardId, Guid listId, AppDbContext db)
    {
        var list = await db.ListsOf(boardId).SingleOrDefaultAsync(l => l.Id == listId);
        if (list is null)
            return Results.NotFound();

        var cards = await db.Cards.CountAsync(c => c.ListId == listId && c.ArchivedAt == null);
        if (!ListRemoval.CanRemove(cards))
            return Refuse.Conflict("Only a List without Cards can be removed.");

        list.RemovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.NoContent();
    }
}
