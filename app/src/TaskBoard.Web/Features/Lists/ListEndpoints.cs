using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Cards;

namespace TaskBoard.Web.Features.Lists;

public static class ListEndpoints
{
    public static void MapListEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/lists", AddAsync);

        var lists = api.MapGroup("/lists/{listId:guid}");
        lists.MapPut("/", RenameAsync);
        lists.MapPost("/cards", AddCardAsync);
        lists.MapPost("/shift", ShiftAsync);
        lists.MapDelete("/", RemoveAsync);
    }

    private static async Task<Results<Ok<CreatedDto>, NotFound, ValidationProblem>> AddAsync(
        Guid boardId, ListNameRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is null)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Required(request.Name, "List name", TextRules.ListName) is { } error)
        {
            return Validation.Problem(error, "name");
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var last = await db.Lists.Where(list => list.BoardId == boardId).MaxAsync(list => (int?)list.Position, ct);
        var list = new CardList { BoardId = boardId, Name = request.Name.Trim(), Position = (last ?? -1) + 1 };
        db.Lists.Add(list);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new CreatedDto(list.Id));
    }

    private static async Task<Results<NoContent, NotFound, ValidationProblem, ProblemHttpResult>> RenameAsync(
        Guid listId, ListNameRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfListAsync(listId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Required(request.Name, "List name", TextRules.ListName) is { } error)
        {
            return Validation.Problem(error, "name");
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var list = await db.Lists.SingleAsync(l => l.Id == listId, ct);
        if (list.RemovedAt is not null)
        {
            return Removed();
        }

        list.Name = request.Name.Trim();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CreatedDto>, NotFound, ValidationProblem, ProblemHttpResult>> AddCardAsync(
        Guid listId, AddCardRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfListAsync(listId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        if (TextRules.Required(request.Title, "Card title", TextRules.CardTitle) is { } error)
        {
            return Validation.Problem(error, "title");
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Lists.AnyAsync(l => l.Id == listId && l.RemovedAt != null, ct))
        {
            return Removed();
        }

        var last = await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
        var card = new Card { ListId = listId, Title = request.Title.Trim(), Position = (last ?? -1) + 1 };
        db.Cards.Add(card);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.Ok(new CreatedDto(card.Id));
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> ShiftAsync(
        Guid listId, ShiftListRequest request, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.BoardOfListAsync(listId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var lists = await db.Lists
            .Where(l => l.BoardId == boardId && l.RemovedAt == null)
            .OrderBy(l => l.Position)
            .ToListAsync(ct);
        if (lists.All(l => l.Id != listId))
        {
            return Removed();
        }

        var order = ListRules.Shift(lists.Select(l => l.Id).ToList(), listId, request.Step);
        foreach (var list in lists)
        {
            list.Position = order.IndexOf(list.Id);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RemoveAsync(
        Guid listId, BoardAccess access, AppDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (await access.BoardOfListAsync(listId, ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var cardCount = await db.Cards.CountAsync(c => c.ListId == listId && c.ArchivedAt == null, ct);
        if (!ListRules.CanRemove(cardCount))
        {
            return TypedResults.Problem("The list has cards. Move or remove them first.", statusCode: StatusCodes.Status409Conflict);
        }

        var list = await db.Lists.SingleAsync(l => l.Id == listId, ct);
        list.RemovedAt ??= time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static ProblemHttpResult Removed() =>
        TypedResults.Problem(MoveRules.ListRemoved, statusCode: StatusCodes.Status409Conflict);
}
