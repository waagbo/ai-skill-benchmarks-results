using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;
using TaskBoard.Shared.Rules;
using static TaskBoard.Server.Boards.Answers;

namespace TaskBoard.Server.Boards;

/// <summary>
/// Who is on a board. Every member sees the members; adding and removing is for who may manage them. A
/// membership is a link between a board and a user, not content, so removing one deletes the row. Assignments
/// stay: they show while the user is a member.
/// </summary>
public static class MemberEndpoints
{
    /// <param name="board">The group of <see cref="BoardAccess.MapBoard"/>.</param>
    public static void MapMemberApi(this RouteGroupBuilder board)
    {
        var members = board.MapGroup("/members");

        members.MapGet("", async (HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var (boardId, role) = (context.Membership().BoardId, context.Membership().Role);
            // The addresses are for who manages the members, to tell people of one name apart.
            var withEmail = role.MayManageMembers();
            return new BoardMembers(role, await db.MembersOn(boardId)
                .Select(m => new MemberSummary(m.UserId, m.User.DisplayName, m.Role, withEmail ? m.User.Email : null))
                .ToArrayAsync(cancel));
        });

        var managing = members.MapOwnerOnly(BoardRoles.MayManageMembers);

        managing.MapPost("", async (
            HttpContext context, AddMemberRequest request, UserManager<AppUser> users, AppDbContext db,
            CancellationToken cancel) =>
        {
            var email = request.Email?.Trim() ?? "";
            if (email.Length == 0)
            {
                return Refusal("Enter an email address.");
            }

            // No address has a NUL, and the database cannot be asked for one.
            var user = email.Contains('\0') ? null : await users.FindByEmailAsync(email);
            if (user is null)
            {
                return Refusal("No user has this email address.");
            }

            // In a change of the board's: of two at once, the second sees what the first added.
            var boardId = context.Membership().BoardId;
            return await BoardChange.ChangeAsync(db, boardId, async () =>
            {
                if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, cancel))
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status409Conflict,
                        detail: "This user is already a member of this board.");
                }

                db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
                return Results.NoContent();
            }, cancel);
        });

        managing.MapDelete("/{userId:guid}", (
            Guid userId, HttpContext context, AppDbContext db, CancellationToken cancel) =>
        {
            var boardId = context.Membership().BoardId;
            return BoardChange.ChangeAsync(db, boardId, async () =>
            {
                var member = await db.BoardMembers
                    .SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, cancel);
                if (member is null)
                {
                    return Results.Problem(
                        statusCode: StatusCodes.Status404NotFound, detail: "This user is not a member of this board.");
                }

                if (!member.Role.MayBeRemoved())
                {
                    return Refusal("The Owner cannot be removed.");
                }

                db.BoardMembers.Remove(member);
                return Results.NoContent();
            }, cancel);
        });
    }
}
