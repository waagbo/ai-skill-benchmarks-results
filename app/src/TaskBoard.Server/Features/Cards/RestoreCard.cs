using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Rules;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class RestoreCard
{
    // Takes part in the board's order, so that the list the card goes to cannot be removed meanwhile.
    public static Task<IResult> HandleAsync(
        Guid boardId, Guid cardId, ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var card = await db.FindCardAsync(boardId, cardId, cancel);
            if (card is null)
            {
                return Results.NotFound();
            }

            var lists = await db.Lists
                .Where(list => list.BoardId == boardId && !list.IsRemoved)
                .OrderBy(list => list.Position).ThenBy(list => list.Id)
                .Select(list => list.Id)
                .ToListAsync(cancel);

            // Out of date: someone else has restored the card already, or removed the last list.
            if (!card.IsArchived || CardRestore.TargetList(lists, card.ListId) is not { } target)
            {
                return Results.Conflict();
            }

            card.Position = await db.BottomOfListAsync(target, cancel);
            card.ListId = target;
            card.IsArchived = false;
            card.RaiseVersion();
            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);
}
