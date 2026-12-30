using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Cards;

internal static class MoveCard
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> HandleAsync(
        Guid cardId, MoveCardRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var userId = user.UserId();
        var cards = db.Cards.VisibleTo(userId).Where(c => c.Id == cardId);
        if (await cards.Select(c => (Guid?)c.BoardId).SingleOrDefaultAsync(ct) is not { } boardId)
        {
            return TypedResults.NotFound();
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, userId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanEdit(role))
        {
            return TypedResults.Forbid(); // before the card, its version and the input are looked at
        }

        var card = await cards.SingleOrDefaultAsync(ct);
        if (card is null || !await db.Lists.VisibleTo(userId).AnyAsync(l => l.Id == request.ListId && l.BoardId == boardId, ct))
        {
            return TypedResults.NotFound();
        }

        if (!CardVersions.Allows(card.Version, card.ArchivedAt is not null, request.Version))
        {
            return Requests.Conflict(CardVersions.Outdated);
        }

        var target = await db.Cards
            .Where(c => c.ListId == request.ListId && c.ArchivedAt == null)
            .OrderBy(c => c.Position)
            .ToListAsync(ct);
        var order = Ordering.Place(target.Select(c => c.Id), card.Id, request.BeforeCardId);
        if (card.ListId == request.ListId && order.SequenceEqual(target.Select(c => c.Id)))
        {
            return TypedResults.NoContent(); // dropped where it was
        }

        card.ListId = request.ListId;
        card.Version++;
        foreach (var other in target.Append(card))
        {
            other.Position = order.IndexOf(other.Id);
        }

        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
