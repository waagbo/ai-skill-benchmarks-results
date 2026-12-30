using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Boards;

internal static class DeleteBoard
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, TimeProvider time, CancellationToken ct)
    {
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is null)
        {
            return TypedResults.NotFound(); // outsiders never take the lock
        }

        await using var change = await db.LockBoardAsync(boardId, ct);
        if (await db.RoleOnAsync(boardId, user.UserId(), ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanDeleteBoard(role))
        {
            return TypedResults.Forbid();
        }

        // Hidden, not removed: every query leaves deleted boards out.
        var now = time.GetUtcNow();
        await db.Boards.Where(b => b.Id == boardId).ExecuteUpdateAsync(set => set.SetProperty(b => b.DeletedAt, now), ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
