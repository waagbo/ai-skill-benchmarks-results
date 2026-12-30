using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Lists;
using TaskBoard.Rules;
using TaskBoard.Rules.Lists;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Lists;

public sealed class ListEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var lists = api.MapBoard().MapGroup("/lists");
        lists.MapPost("", CreateAsync);
        lists.MapPut("/{listId:guid}", RenameAsync);
        lists.MapPost("/{listId:guid}/move", MoveAsync);
        lists.MapDelete("/{listId:guid}", RemoveAsync);
    }

    private static async Task<IResult> CreateAsync(Guid boardId, CreateListRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        var name = request.Name?.Trim() ?? "";
        if (!IsValid(name))
        {
            return InvalidName();
        }

        // So that Lists added at the same time get positions of their own.
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var positions = await database.ListsOf(boardId).Select(list => list.Position).ToListAsync(cancellationToken);
        var list = new BoardList { BoardId = boardId, Name = name, Position = Positions.After(positions) };
        database.Lists.Add(list);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created((string?)null, new ListSummary(list.Id, list.Name));
    }

    private static async Task<IResult> RenameAsync(Guid boardId, Guid listId, RenameListRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        var list = await database.ListsOf(boardId).SingleOrDefaultAsync(list => list.Id == listId, cancellationToken);
        if (list is null)
        {
            return Results.NotFound();
        }

        var name = request.Name?.Trim() ?? "";
        if (!IsValid(name))
        {
            return InvalidName();
        }

        list.Name = name;
        await database.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> MoveAsync(Guid boardId, Guid listId, MoveListRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var lists = await database.ListsOf(boardId).ToListAsync(cancellationToken);
        var moved = lists.SingleOrDefault(list => list.Id == listId);
        if (moved is null)
        {
            return Results.NotFound();
        }

        var reordered = ListOrder.Move(lists, moved, request.Direction);
        for (var position = 0; position < reordered.Count; position++)
        {
            reordered[position].Position = position;
        }

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, Guid listId, AppDbContext database, CancellationToken cancellationToken)
    {
        // So that no Card arrives in the List while it is being removed.
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var list = await database.ListsOf(boardId).SingleOrDefaultAsync(list => list.Id == listId, cancellationToken);
        if (list is null)
        {
            return Results.NotFound();
        }

        var cardsArchived = await database.Cards.Where(card => card.ListId == listId).Select(card => card.Archived).ToListAsync(cancellationToken);
        if (!ListRemoval.IsAllowed(cardsArchived))
        {
            return Results.Problem(
                $"\"{list.Name}\" still has cards. Move or remove them before removing the list.",
                statusCode: StatusCodes.Status409Conflict);
        }

        list.Removed = true;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static bool IsValid(string name) => name.Length is > 0 and <= ListSummary.MaxNameLength;

    private static IResult InvalidName() =>
        Results.Problem($"A list needs a name of at most {ListSummary.MaxNameLength} characters.", statusCode: StatusCodes.Status400BadRequest);
}
