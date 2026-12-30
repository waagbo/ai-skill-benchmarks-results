using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder board)
    {
        var members = board.MapGroup("/members").AddEndpointFilter<OwnerOnlyFilter>();

        members.MapPost("/", async (
            Guid boardId, AddMemberRequest request, AppDbContext db, UserManager<AppUser> users, HttpContext http) =>
        {
            var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null)
            {
                return ApiResults.NotFound("No user has that email address.");
            }

            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id))
            {
                return ApiResults.Conflict($"{user.DisplayName} is already a member.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });

        members.MapDelete("/{userId:guid}", async (Guid boardId, Guid userId, AppDbContext db, HttpContext http) =>
        {
            var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
            if (member is null)
            {
                return ApiResults.NotFound("That person is not a member of the board.");
            }

            if (member.Role == BoardRole.Owner)
            {
                return ApiResults.BadRequest("The owner cannot be removed from the board.");
            }

            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync();

            // Someone who is no longer a member is no longer assigned to anything on the board.
            var assigned = await db.Cards
                .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
                .Include(c => c.Assignees)
                .ToListAsync();
            foreach (var card in assigned)
            {
                card.Assignees.RemoveAll(a => a.UserId == userId);
                card.Version++;
            }

            await db.SaveChangesAsync();
            return await BoardReader.ReadAsync(db, boardId, http);
        });
    }
}
