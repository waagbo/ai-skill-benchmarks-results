using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class MoveCard
{
    public static Task<IResult> HandleAsync(
        Guid boardId, Guid cardId, MoveCardRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var card = await db.FindCardAsync(boardId, cardId, cancel);
            if (card is null)
            {
                return Results.NotFound();
            }

            var target = await db.Lists.SingleOrDefaultAsync(
                list => list.Id == request.ToListId && list.BoardId == boardId, cancel);
            if (target is null)
            {
                return Results.BadRequest();
            }

            // Out of date: someone else has archived the card or taken it to another list, or removed the target.
            // Reordering and editing do not get in the way, so no version is sent.
            if (card.IsArchived || card.ListId != request.FromListId || target.IsRemoved)
            {
                return Results.Conflict();
            }

            var cards = await db.Cards
                .Where(other => other.ListId == target.Id && !other.IsArchived)
                .OrderBy(other => other.Position)
                .ToListAsync(cancel);
            var placed = CardPlacement.Place(cards, card, cards.Find(other => other.Id == request.BeforeCardId));
            for (var position = 0; position < placed.Length; position++)
            {
                placed[position].Position = position;
            }

            // Another list is a change to the card; another place in the same list is not.
            if (card.ListId != target.Id)
            {
                card.ListId = target.Id;
                card.RaiseVersion();
            }

            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);
}
