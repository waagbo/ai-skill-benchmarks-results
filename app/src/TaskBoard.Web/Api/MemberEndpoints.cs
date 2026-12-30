using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");
        members.MapPost("/", (Guid boardId, AddMemberRequest request, ClaimsPrincipal user, BoardGate gate, AppDbContext db, UserManager<AppUser> users, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                var email = request.Email.Trim();
                var added = email.Length is > 0 and <= Limits.Email && !email.Contains('\0') ? await users.FindByEmailAsync(email) : null;
                if (added is null)
                {
                    return Refusals.Conflict("unknown_email", $"No user has the email address {email}.");
                }

                if (!await db.Members.AnyAsync(m => m.BoardId == board.Id && m.UserId == added.Id, cancel))
                {
                    db.Members.Add(new BoardMember { BoardId = board.Id, UserId = added.Id });
                }

                return null;
            }, cancel, ownerOnly: true));

        members.MapDelete("/{memberId:guid}", (Guid boardId, Guid memberId, ClaimsPrincipal user, BoardGate gate, AppDbContext db, CancellationToken cancel) =>
            gate.ChangeAsync(boardId, user.UserId(), async board =>
            {
                if (memberId == board.OwnerId)
                {
                    return Refusals.Conflict("owner_stays", "The owner cannot be removed.");
                }

                // Archived cards included. Unassigning changes a card, so its version goes up.
                var assigned = db.Cards.Where(c => c.BoardId == board.Id && db.Assignees.Any(a => a.CardId == c.Id && a.UserId == memberId));
                await assigned.ExecuteUpdateAsync(c => c.SetProperty(x => x.Version, x => x.Version + 1), cancel);
                await db.Assignees.Where(a => a.UserId == memberId && db.Cards.Any(c => c.Id == a.CardId && c.BoardId == board.Id))
                    .ExecuteDeleteAsync(cancel);
                await db.Members.Where(m => m.BoardId == board.Id && m.UserId == memberId).ExecuteDeleteAsync(cancel);
                return null;
            }, cancel, ownerOnly: true));
    }
}
