using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Domain;

namespace TaskBoard.Web.Features.Members;

internal static class AddMember
{
    public static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> HandleAsync(
        Guid boardId, AddMemberRequest request, ClaimsPrincipal user, BoardDbContext db, UserManager<AppUser> users, CancellationToken ct)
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

        var added = TextRules.Required(request.Email, 256) is { } email ? await users.FindByEmailAsync(email) : null;
        if (added is null)
        {
            return Requests.Invalid(nameof(request.Email), "No user has that email address.");
        }

        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id, ct))
        {
            return Requests.Conflict($"{added.DisplayName} is already a member of this board.");
        }

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = added.Id, Role = given });
        await db.SaveChangesAsync(ct);
        await change.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
