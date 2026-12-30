using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Cards;

internal static class RestoreCard
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> HandleAsync(
        Guid cardId, CardVersionRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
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

        if (card.ArchivedAt is null || card.Version != request.Version)
        {
            return Requests.Conflict(CardVersions.Outdated);
        }

        var lists = await db.Lists
            .Where(l => l.BoardId == boardId && l.RemovedAt == null)
            .OrderBy(l => l.Position)
            .Select(l => l.Id)
            .ToListAsync(ct);
        if (RestoreTarget.Choose(card.ListId, lists) is not { } listId)
        {
            return Requests.Conflict(RestoreTarget.NoList);
        }

        var last = await db.Cards.Where(c => c.ListId == listId && c.ArchivedAt == null).MaxAsync(c => (int?)c.Position, ct);
        (card.ListId, card.Position, card.ArchivedAt) = (listId, (last ?? -1) + 1, null);
        card.Version++;
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
