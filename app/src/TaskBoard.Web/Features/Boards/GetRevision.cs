using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Boards;

/// <summary>Asked for by every open board every few seconds, so it reads one number.</summary>
internal static class GetRevision
{
    public static async Task<Results<Ok<BoardRevision>, NotFound>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        var revision = await db.Boards
            .VisibleTo(user.UserId())
            .Where(b => b.Id == boardId)
            .Select(b => (long?)b.Revision)
            .SingleOrDefaultAsync(ct);

        return revision is { } number ? TypedResults.Ok(new BoardRevision(number)) : TypedResults.NotFound();
    }
}
