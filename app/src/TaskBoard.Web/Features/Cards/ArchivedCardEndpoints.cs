using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Removing a Card from the Board, which archives it, and getting it back.</summary>
internal sealed class ArchivedCardEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes)
    {
        routes.Board.MapDelete("/cards/{cardId:guid}", Archive);
        routes.Board.MapGet("/archived-cards", GetAll);
        routes.Board.MapPost("/cards/{cardId:guid}/restore", Restore);
    }

    private static async Task<IResult> Archive(Guid cardId, BoardMember member, AppDbContext db)
    {
        var card = db.Cards.Where(c => c.Id == cardId && c.List.BoardId == member.BoardId);

        // One statement, so that it cannot collide with a Save of the same Card. The raised version
        // makes a Save made from before this stale.
        var archived = await card.Where(c => !c.IsArchived).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsArchived, true)
            .SetProperty(c => c.Version, c => c.Version + 1));

        // Already archived is what was asked for.
        return archived > 0 || await card.AnyAsync() ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<List<ArchivedCardDto>> GetAll(BoardMember member, AppDbContext db) =>
        await db.Cards
            .Where(c => c.IsArchived && c.List.BoardId == member.BoardId)
            .OrderBy(c => c.Title).ThenBy(c => c.Id)
            .Select(c => new ArchivedCardDto(c.Id, c.Title, c.ListId, c.List.Name, c.List.IsRemoved))
            .ToListAsync();

    private static Task<IResult> Restore(Guid cardId, RestoreCardRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, () => RestoreInTurnAsync(cardId, request, member, db));

    private static async Task<IResult> RestoreInTurnAsync(Guid cardId, RestoreCardRequest request, BoardMember member, AppDbContext db)
    {
        var card = await db.Cards
            .Where(c => c.Id == cardId && c.List.BoardId == member.BoardId)
            .Select(c => new { c.IsArchived, c.ListId, c.List.Name, c.List.IsRemoved })
            .SingleOrDefaultAsync();
        if (card is null)
        {
            return Results.NotFound();
        }

        // Someone else restored it first: it is on the Board, which is what was asked for.
        if (!card.IsArchived)
        {
            return Results.NoContent();
        }

        var listId = card.ListId;
        if (card.IsRemoved)
        {
            if (request.ListId is not { } chosen)
            {
                return Results.Problem(
                    $"The list \"{card.Name}\" has been removed. Choose another list for the card.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            if (!await db.ListsOn(member.BoardId).AnyAsync(l => l.Id == chosen))
            {
                return Refusals.Invalid("listId", "That list is not on the board.");
            }

            listId = chosen;
        }

        var position = await CardEndpoints.BottomOfAsync(db, listId);
        await db.Cards.Where(c => c.Id == cardId && c.IsArchived).ExecuteUpdateAsync(set => set
            .SetProperty(c => c.IsArchived, false)
            .SetProperty(c => c.ListId, listId)
            .SetProperty(c => c.Position, position)
            .SetProperty(c => c.Version, c => c.Version + 1));
        return Results.NoContent();
    }
}
