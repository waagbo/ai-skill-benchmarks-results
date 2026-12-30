using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

/// <summary>
/// A drag of a Card. Unlike a save from the card dialog it asks only that the Card is still in the List the Member saw
/// it in, so other changes to the Card do not stand in its way.
/// </summary>
public sealed class CardMoveEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api) => api.MapBoard().MapPost("/cards/{cardId:guid}/move", MoveCard);

    private static async Task<IResult> MoveCard(Guid boardId, Guid cardId, MoveCardRequest request, AppDbContext db)
    {
        await using var transaction = await db.LockBoardAsync(boardId);
        var card = await db.CardsOf(boardId).SingleOrDefaultAsync(c => c.Id == cardId);
        if (card is null)
            return Results.NotFound();
        if (card.ListId != request.FromListId)
            return Refuse.Conflict("Someone else has moved this card.");
        if (!await db.ListsOf(boardId).AnyAsync(l => l.Id == request.ToListId))
            return Refuse.Conflict("That list is no longer on the board.");

        var there = await db.CardsOf(boardId).Where(c => c.ListId == request.ToListId).ToListAsync();
        var order = CardPlacement.Place([.. there.Select(c => c.Id)], card.Id, request.AboveCardId);

        // Changing place within the List leaves the version, so that an open card dialog can still save.
        if (card.ListId != request.ToListId)
        {
            card.ListId = request.ToListId;
            card.Version++;
        }
        var cards = there.Union([card]).ToDictionary(c => c.Id);
        for (var position = 0; position < order.Count; position++)
            cards[order[position]].Position = position;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }
}
