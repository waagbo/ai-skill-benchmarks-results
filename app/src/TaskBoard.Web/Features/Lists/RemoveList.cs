using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Lists;

internal static class RemoveList
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> HandleAsync(
        Guid listId, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        var mine = db.Lists.VisibleTo(user.UserId()).Where(l => l.Id == listId);
        if (await mine.Select(l => (Guid?)l.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        // Under the lock no card can be added or moved in between the count and the removal.
        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid();
        }

        var list = await mine.SingleOrDefaultAsync(ct);
        if (list is null)
        {
            return TypedResults.NotFound();
        }

        var cardsLeft = await db.Cards.CountAsync(c => c.ListId == listId && c.ArchivedAt == null, ct);
        if (ListRemoval.Refusal(cardsLeft) is { } refusal)
        {
            return Requests.Conflict(refusal);
        }

        list.RemovedAt = time.GetUtcNow();
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
