using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");

        members.MapPost("/", (Guid boardId, AddMemberRequest request, ClaimsPrincipal user,
                AppDbContext db, UserManager<User> users, ILogger<BoardMember> log) =>
            db.ChangeBoardAsync(boardId, user, async board =>
            {
                if (board.OwnerId != user.UserId())
                {
                    return OwnerOnly();
                }

                var added = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
                if (added is null)
                {
                    return BoardChange.Invalid("No user has that email address.");
                }

                if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id))
                {
                    return BoardChange.Invalid($"{added.DisplayName} is already a member.");
                }

                db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = added.Id });
                log.LogInformation("User {UserId} adds member {MemberId} to board {BoardId}", user.UserId(), added.Id, boardId);
                return Results.NoContent();
            }));

        members.MapDelete("/{memberId:guid}", (Guid boardId, Guid memberId, ClaimsPrincipal user,
                AppDbContext db, ILogger<BoardMember> log) =>
            db.ChangeBoardAsync(boardId, user, async board =>
            {
                if (board.OwnerId != user.UserId())
                {
                    return OwnerOnly();
                }

                if (memberId == board.OwnerId)
                {
                    return BoardChange.Invalid("The owner cannot be removed.");
                }

                var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == memberId);
                if (member is null)
                {
                    return Results.NotFound();
                }

                // Someone without access to the board is not left assigned to its cards.
                var assigned = await db.Cards
                    .Include(c => c.Assignees)
                    .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.Id == memberId))
                    .ToListAsync();
                foreach (var card in assigned)
                {
                    card.Assignees.RemoveAll(a => a.Id == memberId);
                    card.Version++;
                }

                db.BoardMembers.Remove(member);
                log.LogInformation("User {UserId} removes member {MemberId} from board {BoardId}", user.UserId(), memberId, boardId);
                return Results.NoContent();
            }));
    }

    private static IResult OwnerOnly() =>
        Results.Problem("Only the owner can manage the members.", statusCode: StatusCodes.Status403Forbidden);
}
