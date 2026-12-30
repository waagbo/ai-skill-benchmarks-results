using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

internal static class ListBoards
{
    public static async Task<BoardSummary[]> HandleAsync(ClaimsPrincipal user, BoardDbContext db, CancellationToken ct) =>
        await db.Boards
            .VisibleTo(user.UserId())
            .OrderBy(b => b.CreatedAt).ThenBy(b => b.Name)
            .Select(b => new BoardSummary(b.Id, b.Name))
            .ToArrayAsync(ct);
}
