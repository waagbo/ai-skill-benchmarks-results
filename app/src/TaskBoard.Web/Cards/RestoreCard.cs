using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class RestoreCard
{
    public static async Task<Results<Ok<CardDto>, NotFound, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid cardId, RestoreCardRequest request,
        ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var card = await db.Cards.WithDetails().SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId, ct);
        if (card is null)
            return TypedResults.NotFound();
        if (card.ArchivedAt is null)
            return Problems.Conflict(CardMessages.NotArchived);

        var lists = await db.Lists.Where(l => l.BoardId == boardId && l.RemovedAt == null).Select(l => l.Id).ToListAsync(ct);
        if (Restore.Target(card.ListId, lists, request.ListId) is not { } listId)
            return Problems.Conflict(CardMessages.ChooseList);

        await db.PlaceAsync(card, listId, int.MaxValue, ct);
        card.ArchivedAt = null;
        card.Version++;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Problems.Conflict(CardMessages.ChangedByOther);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.Ok(card.ToDto());
    }
}
