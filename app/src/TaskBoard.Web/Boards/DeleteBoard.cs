using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

internal static class DeleteBoard
{
    /// <summary>
    /// Marks the board as deleted. Everything on it then answers "not found", because every board endpoint
    /// looks it up through <see cref="BoardAccess.VisibleTo"/>. No row is removed.
    /// </summary>
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult>> HandleAsync(
        Guid boardId, ClaimsPrincipal user, BoardDbContext db, TimeProvider clock, CancellationToken ct)
    {
        if (await db.OwnerOfAsync(boardId, user.GetUserId(), ct) is not { } ownerId)
            return TypedResults.NotFound();
        if (ownerId != user.GetUserId())
            return TypedResults.Forbid();

        await db.Boards.Where(b => b.Id == boardId)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.DeletedAt, clock.GetUtcNow()), ct);
        return TypedResults.NoContent();
    }
}
