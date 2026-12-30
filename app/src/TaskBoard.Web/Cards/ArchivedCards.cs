using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Cards;

internal static class ArchivedCards
{
    /// <summary>The board's archived cards, the most recently removed first.</summary>
    public static async Task<Results<Ok<ArchivedCardDto[]>, NotFound>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.IsMemberAsync(boardId, user.GetUserId(), ct))
            return TypedResults.NotFound();

        var cards = await db.Cards.AsNoTracking()
            .Where(c => c.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Include(c => c.List)
            .WithDetails()
            .ToListAsync(ct);

        return TypedResults.Ok(cards
            .Select(c => new ArchivedCardDto(c.ToDto(), c.List.Name, c.List.RemovedAt is not null))
            .ToArray());
    }
}
