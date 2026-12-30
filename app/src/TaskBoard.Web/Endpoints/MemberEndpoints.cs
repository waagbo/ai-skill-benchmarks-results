using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Rules;
using static TaskBoard.Web.Endpoints.BoardEndpoints;

namespace TaskBoard.Web.Endpoints;

/// <summary>Every member can see who is on a board; only the owner can change that.</summary>
public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this IEndpointRouteBuilder board)
    {
        var members = board.MapGroup("/members");

        members.MapPost("", (Guid boardId, AddMemberRequest request, ClaimsPrincipal principal, AppDbContext db, UserManager<AppUser> users) =>
            ChangeBoardAsync(db, boardId, principal, async membership =>
            {
                var user = await users.FindByEmailAsync(request.Email.Trim());
                var alreadyMember = user is not null && await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id);
                if (MemberRules.Add(membership.Role, user, alreadyMember) is { } error)
                {
                    return error;
                }

                db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user!.Id, Role = BoardRole.Member, AddedAt = DateTimeOffset.UtcNow });
                return null;
            }));

        members.MapDelete("/{userId:guid}", (Guid boardId, Guid userId, ClaimsPrincipal principal, AppDbContext db) =>
            ChangeBoardAsync(db, boardId, principal, async membership =>
            {
                var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
                if (MemberRules.Remove(membership.Role, member) is { } error)
                {
                    return error;
                }

                // Someone who can no longer see the board should not stay assigned to its cards.
                var assigned = await db.Cards
                    .Include(c => c.Assignees)
                    .Where(c => c.List!.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
                    .ToListAsync();
                assigned.ForEach(card => CardRules.Unassign(card, userId));

                db.BoardMembers.Remove(member!);
                return null;
            }));
    }
}
