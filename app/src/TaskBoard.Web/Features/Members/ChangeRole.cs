using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Members;

internal static class ChangeRole
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid boardId, Guid userId, ChangeRoleRequest request, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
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

        if (request.Role is not { } given || !BoardPermissions.IsAssignable(given))
        {
            return Requests.Invalid(nameof(request.Role), MemberEndpoints.ChooseRole);
        }

        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanChangeRole(member.Role))
        {
            return Requests.Conflict("The owner's role cannot be changed.");
        }

        member.Role = given; // cards are left as they are: a viewer can be assigned too
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
