using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this RouteGroupBuilder board)
    {
        board.MapPost("/members", async (Guid boardId, AddMemberRequest request, HttpContext http,
            UserManager<AppUser> users, AppDbContext db, ILoggerFactory loggers, CancellationToken cancellation) =>
        {
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null)
            {
                return Problems.NotFound("No user has that email address.");
            }

            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, cancellation))
            {
                return Problems.Conflict($"{user.DisplayName} is already a member.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync(cancellation);
            Logger(loggers).LogInformation("User {UserId} added member {MemberId} to board {BoardId}",
                http.User.UserId(), user.Id, boardId);
            return Results.NoContent();
        }).RequireBoardOwner();

        board.MapDelete("/members/{userId:guid}", async (Guid boardId, Guid userId, HttpContext http, AppDbContext db,
            ILoggerFactory loggers, CancellationToken cancellation) =>
        {
            var member = await db.BoardMembers
                .SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, cancellation);
            if (member is null)
            {
                return Problems.NotFound("That person is not a member of this board.");
            }

            if (member.Role == BoardRole.Owner)
            {
                return Problems.Invalid("The owner cannot be removed from the board.");
            }

            await db.Cards.Where(c => c.List.BoardId == boardId)
                .SelectMany(c => c.Assignees)
                .Where(a => a.UserId == userId)
                .ExecuteDeleteAsync(cancellation);
            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync(cancellation);
            Logger(loggers).LogInformation("User {UserId} removed member {MemberId} from board {BoardId}",
                http.User.UserId(), userId, boardId);
            return Results.NoContent();
        }).RequireBoardOwner();
    }

    private static ILogger Logger(ILoggerFactory loggers) => loggers.CreateLogger("TaskBoard.Web.Members");
}
