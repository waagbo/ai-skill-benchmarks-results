using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class GetCard
{
    /// <summary>The card as it is now, for the dialog. An archived card cannot be opened.</summary>
    public static async Task<Results<Ok<CardDto>, NotFound>> HandleAsync(
        Guid boardId, Guid cardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        var card = await db.Cards.AsNoTracking().WithDetails()
            .SingleOrDefaultAsync(c => c.Id == cardId && c.BoardId == boardId && c.ArchivedAt == null, ct);
        return card is null ? TypedResults.NotFound() : TypedResults.Ok(card.ToDto());
    }
}
