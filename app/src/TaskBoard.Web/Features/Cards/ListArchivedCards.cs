using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Cards;

internal static class ListArchivedCards
{
    public static async Task<Results<Ok<ArchivedCard[]>, NotFound>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (!await db.Boards.VisibleTo(user.UserId()).AnyAsync(b => b.Id == boardId, ct))
        {
            return TypedResults.NotFound();
        }

        return TypedResults.Ok(await db.Cards
            .Where(c => c.BoardId == boardId && c.ArchivedAt != null)
            .OrderByDescending(c => c.ArchivedAt)
            .Select(c => new ArchivedCard(
                c.Id, c.Title, c.Labels.OrderBy(l => l.Position).Select(l => l.LabelId).ToArray(),
                c.List.Name, c.ArchivedAt!.Value, c.Version))
            .ToArrayAsync(ct));
    }
}
