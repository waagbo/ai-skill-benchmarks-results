using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Cards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Cards;

internal static class ArchiveCard
{
    // Takes part in the board's order like a save does, which is what makes comparing versions safe.
    public static Task<IResult> HandleAsync(
        Guid boardId, Guid cardId, ArchiveCardRequest request,
        ClaimsPrincipal principal, AppDbContext db, CancellationToken cancel) =>
        db.ChangeBoardAsync(boardId, principal.GetUserId(), async () =>
        {
            var card = await db.FindCardAsync(boardId, cardId, cancel);
            if (card is null)
            {
                return Results.NotFound();
            }

            // As for a save: a card that someone else has archived meanwhile is a conflict.
            if (card.IsArchived || card.Version != request.Version)
            {
                return Results.Conflict();
            }

            // Marked, not removed (ADR 0001). Everything else stays as it is, for when it is restored.
            card.IsArchived = true;
            card.RaiseVersion();
            await db.SaveChangesAsync(cancel);
            return Results.NoContent();
        }, cancel);
}
