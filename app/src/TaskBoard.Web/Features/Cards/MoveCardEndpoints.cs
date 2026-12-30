using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Cards;

/// <summary>Moving a Card by dragging it.</summary>
internal sealed class MoveCardEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes) => routes.Board.MapPost("/cards/{cardId:guid}/move", Move);

    private static Task<IResult> Move(Guid cardId, MoveCardRequest request, BoardMember member, AppDbContext db) =>
        db.InBoardTurnAsync(member.BoardId, async () =>
        {
            var card = await db.Cards
                .Where(c => c.Id == cardId && c.List.BoardId == member.BoardId && !c.IsArchived)
                .Select(c => new { c.ListId })
                .SingleOrDefaultAsync();
            if (card is null)
            {
                return Results.NotFound();
            }

            if (!await db.ListsOn(member.BoardId).AnyAsync(l => l.Id == request.ListId))
            {
                return Refusals.Invalid("listId", "That list is no longer on the board.");
            }

            var target = await db.Cards
                .Where(c => c.ListId == request.ListId && !c.IsArchived)
                .OrderBy(c => c.Position)
                .Select(c => new { c.Id, c.Position })
                .ToListAsync();
            var order = CardPlacement.Place([.. target.Select(c => c.Id)], cardId, request.BeforeCardId);
            if (order is null)
            {
                return Results.Problem("The board has changed since you started the move.", statusCode: StatusCodes.Status409Conflict);
            }

            // Written directly, not through tracked entities: shifting a Card must neither change its version
            // nor fail because someone has just saved it.
            if (card.ListId != request.ListId)
            {
                // Archiving does not wait for the Board, so it may have happened since the Card was read.
                var moved = await db.Cards.Where(c => c.Id == cardId && !c.IsArchived).ExecuteUpdateAsync(set => set
                    .SetProperty(c => c.ListId, request.ListId)
                    .SetProperty(c => c.Version, c => c.Version + 1));
                if (moved == 0)
                {
                    return Results.NotFound();
                }
            }

            var positions = target.ToDictionary(c => c.Id, c => c.Position);
            for (var position = 0; position < order.Count; position++)
            {
                var id = order[position];
                if (id == cardId || positions[id] != position)
                {
                    await db.Cards.Where(c => c.Id == id && c.ListId == request.ListId)
                        .ExecuteUpdateAsync(set => set.SetProperty(c => c.Position, position));
                }
            }

            return Results.NoContent();
        });
}
