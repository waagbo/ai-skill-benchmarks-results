using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class ArchiveCard
{
    public static async Task<Results<NoContent, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid cardId, ArchiveCardRequest request,
        ClaimsPrincipal user, BoardDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound(); // do not reveal that the board exists

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var card = await db.Cards.SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, ct);
        if (card is null)
            return TypedResults.NotFound();
        if (card.ArchivedAt is not null)
            return Problems.Conflict(CardMessages.Archived);
        if (card.Version != request.Version)
            return Problems.Conflict(CardMessages.ChangedByOther);

        card.ArchivedAt = clock.GetUtcNow(); // archived, never deleted
        card.Version++; // concurrency token, so a racing save fails
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problems.Conflict(CardMessages.ChangedByOther);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
