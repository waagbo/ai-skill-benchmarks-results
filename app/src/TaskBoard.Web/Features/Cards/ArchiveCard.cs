using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Cards;

internal static class ArchiveCard
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> HandleAsync(
        Guid cardId, CardVersionRequest request, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        var cards = db.Cards.VisibleTo(user.UserId()).Where(c => c.Id == cardId);
        if (await cards.Select(c => (Guid?)c.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid(); // before the card, its version and the input are looked at
        }

        var card = await cards.SingleOrDefaultAsync(ct);
        if (card is null)
        {
            return TypedResults.NotFound();
        }

        if (!CardVersions.Allows(card.Version, card.ArchivedAt is not null, request.Version))
        {
            return Requests.Conflict(CardVersions.Outdated);
        }

        card.ArchivedAt = time.GetUtcNow();
        card.Version++;
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
