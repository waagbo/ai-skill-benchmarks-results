using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class MoveCard
{
    public static async Task<Results<Ok<CardDto>, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid cardId, MoveCardRequest request,
        ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var card = await db.Cards.WithDetails().SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, ct);
        var target = await db.Lists.AsNoTracking()
            .SingleOrDefaultAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct);
        if (card is null || target is null)
            return TypedResults.NotFound();
        if (card.ArchivedAt is not null)
            return Problems.Conflict(CardMessages.Archived);
        if (card.Version != request.Version)
            return Problems.Conflict(CardMessages.ChangedByOther);
        if (target.RemovedAt is not null)
            return Problems.Conflict(CardMessages.ListRemoved);

        if (await db.PlaceAsync(card, request.ListId, request.Index, ct))
        {
            card.Version++;
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Saved by someone else between the read and the write; the transaction is rolled back.
                return Problems.Conflict(CardMessages.ChangedByOther);
            }

            await transaction.CommitAsync(ct);
        }

        return TypedResults.Ok(card.ToDto());
    }
}
