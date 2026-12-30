using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Members;

internal static class RemoveMember
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid userId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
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

        if (!BoardPermissions.CanManageMembers(role))
        {
            return TypedResults.Forbid();
        }

        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanBeRemoved(member.Role))
        {
            return Requests.Conflict("The owner cannot be removed.");
        }

        // Unassigning changes those cards, so their versions go up: an open dialog cannot undo it.
        var assigned = await db.Cards
            .Where(c => c.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
            .Include(c => c.Assignees)
            .ToListAsync(ct);
        foreach (var card in assigned)
        {
            card.Assignees.RemoveAll(a => a.UserId == userId);
            card.Version++;
        }

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
