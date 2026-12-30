using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Security;
using TaskBoard.Shared;

namespace TaskBoard.Server.Boards;

public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/members", AddAsync).RequireBoardOwner().RequireRateLimiting(SecuritySetup.AddMemberRateLimit);
        board.MapDelete("/members/{userId:guid}", RemoveAsync).RequireBoardOwner();
    }

    private static Task<IResult> AddAsync(Guid boardId, AddMemberRequest request, AppDbContext db, UserManager<AppUser> users) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            if (Validation.CheckText(request.Email, Limits.Email, "email", "an email address", out var email) is { } invalid)
            {
                return invalid;
            }

            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                return Validation.Invalid("email", "No user has that email address.");
            }

            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id))
            {
                return Validation.Invalid("email", $"{user.DisplayName} is already a member.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync();
            return Results.Ok(new MemberDto(user.Id, user.Email!, user.DisplayName, BoardRole.Member));
        });

    private static Task<IResult> RemoveAsync(Guid boardId, Guid userId, AppDbContext db) =>
        db.ChangeBoardAsync(boardId, async () =>
        {
            var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
            if (member is null)
            {
                return Results.NotFound();
            }

            if (member.Role == BoardRole.Owner)
            {
                return Validation.Invalid("userId", "The owner cannot be removed from the board.");
            }

            // Someone who has left cannot stay assigned. The new version tells an open card dialog about it.
            var assigned = db.Cards.Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId));
            await assigned.ExecuteUpdateAsync(set => set.SetProperty(c => c.Version, c => c.Version + 1));
            await db.CardAssignees
                .Where(a => a.UserId == userId && db.Cards.Any(c => c.Id == a.CardId && c.List.BoardId == boardId))
                .ExecuteDeleteAsync();

            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
}
