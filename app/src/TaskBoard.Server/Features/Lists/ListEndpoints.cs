using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Shared.Lists;
using TaskBoard.Shared.Ordering;

namespace TaskBoard.Server.Features.Lists;

public static class ListEndpoints
{
    public static void MapListEndpoints(this IEndpointRouteBuilder routes)
    {
        var lists = routes.MapBoardGroup().MapGroup("/lists");
        lists.MapPost("", AddList);
        lists.MapPut("/{listId:guid}/name", RenameList);
        lists.MapPost("/{listId:guid}/move", MoveList);
        lists.MapDelete("/{listId:guid}", RemoveList);
    }

    private static async Task<IResult> AddList(Guid boardId, ListNameRequest request, AppDbContext db)
    {
        if (ListName.Error(request.Name) is { } error)
            return Refused(error);

        await using var transaction = await db.Database.BeginTransactionAsync();
        var lists = await LockedListsAsync(db, boardId);
        var list = new BoardList
        {
            Id = Guid.CreateVersion7(),
            BoardId = boardId,
            Name = request.Name.Trim(),
            Rank = Rank.Between(lists.LastOrDefault()?.Rank, null),
        };
        db.Add(list);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.Created((string?)null, new ListInfo { Id = list.Id, Name = list.Name, Cards = [] });
    }

    private static async Task<IResult> RenameList(Guid boardId, Guid listId, ListNameRequest request, AppDbContext db)
    {
        var list = await db.ListsOn(boardId).SingleOrDefaultAsync(l => l.Id == listId);
        if (list is null)
            return Results.NotFound();
        if (ListName.Error(request.Name) is { } error)
            return Refused(error);

        list.Name = request.Name.Trim();
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> MoveList(Guid boardId, Guid listId, MoveListRequest request, AppDbContext db)
    {
        if (!Enum.IsDefined(request.Direction))
            return Results.BadRequest();

        await using var transaction = await db.Database.BeginTransactionAsync();
        var lists = await LockedListsAsync(db, boardId);
        var index = lists.FindIndex(l => l.Id == listId);
        if (index < 0)
            return Results.NotFound();

        if (ListOrder.RankAfterMove([.. lists.Select(l => l.Rank)], index, request.Direction) is { } rank)
        {
            lists[index].Rank = rank;
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }

        return Results.NoContent();
    }

    private static async Task<IResult> RemoveList(Guid boardId, Guid listId, AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // Waits for Cards on their way into the List, and makes later ones wait, see HoldListAsync.
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Lists" WHERE "Id" = {listId} FOR UPDATE""");
        if (await db.ListsOn(boardId).SingleOrDefaultAsync(l => l.Id == listId) is not { } list)
            return Results.NotFound();
        if (await db.Set<Card>().AnyAsync(c => c.ListId == listId && !c.IsArchived))
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Move or archive the cards in this list before removing it.");

        list.IsRemoved = true;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static IResult Refused(string nameError) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { ["name"] = [nameError] });

    /// <summary>
    /// The Lists of the Board in order. Until the transaction ends, other requests that add or move a
    /// List of this Board wait here, so that no two Lists get the same rank.
    /// </summary>
    private static async Task<List<BoardList>> LockedListsAsync(AppDbContext db, Guid boardId)
    {
        await db.LockBoardAsync(boardId);
        return await db.ListsOn(boardId)
            .OrderBy(l => l.Rank).ThenBy(l => l.Id)
            .ToListAsync();
    }
}
