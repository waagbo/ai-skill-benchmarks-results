using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Archive;
using TaskBoard.Rules.Archive;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Features.Lists;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Archive;

public sealed class ArchiveEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var board = api.MapBoard();
        board.MapGet("/archive", ListAsync);
        board.MapPost("/cards/{cardId:guid}/archive", ArchiveAsync);
        board.MapPost("/cards/{cardId:guid}/restore", RestoreAsync);
    }

    private static async Task<IResult> ListAsync(Guid boardId, AppDbContext database, CancellationToken cancellationToken) =>
        Results.Ok(await database.Cards
            .Where(card => card.Archived && card.List.BoardId == boardId)
            .OrderBy(card => card.Title).ThenBy(card => card.Id)
            .Select(card => new ArchivedCard(card.Id, card.Title, card.ListId, card.List.Name, card.List.Removed))
            .ToListAsync(cancellationToken));

    private static async Task<IResult> ArchiveAsync(Guid boardId, Guid cardId, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var card = await database.FindCardAsync(boardId, cardId, cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (!card.Archived)
        {
            card.Archived = true;
            // So that a dialog opened before stays unable to Save, also after the Card is restored.
            card.Version++;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> RestoreAsync(Guid boardId, Guid cardId, RestoreCardRequest request, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var card = await database.FindCardAsync(boardId, cardId, cancellationToken);
        if (card is null)
        {
            return Results.NotFound();
        }

        if (!card.Archived)
        {
            return Results.NoContent();
        }

        var oldListRemoved = await database.Lists.AnyAsync(list => list.Id == card.ListId && list.Removed, cancellationToken);
        if (Restore.TargetList(card.ListId, oldListRemoved, request.ListId) is not { } listId)
        {
            return Results.Problem("The list this card was in is gone. Choose another one.", statusCode: StatusCodes.Status409Conflict);
        }

        if (!await database.ListsOf(boardId).AnyAsync(list => list.Id == listId, cancellationToken))
        {
            return Results.Problem("That list is no longer on the board.", statusCode: StatusCodes.Status400BadRequest);
        }

        // Read before the Card counts as one of the List's Cards again.
        card.Position = await database.BottomOfAsync(listId, cancellationToken);
        card.ListId = listId;
        card.Archived = false;
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }
}
