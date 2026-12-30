using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

/// <summary>For the owner. Members read the member list as part of the board.</summary>
internal static class MemberEndpoints
{
    public static void MapMemberEndpoints(this RouteGroupBuilder board)
    {
        var members = board.MapGroup("/members").AddEndpointFilter(BoardAccess.RequireOwnerAsync);
        members.MapPost("/", AddMemberAsync);
        members.MapDelete("/{userId:guid}", RemoveMemberAsync);
    }

    private static async Task<IResult> AddMemberAsync(
        Guid boardId,
        AddMemberRequest request,
        UserManager<User> users,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Problems.Invalid("email", "No user has this email address.");
        }

        var member = await db.BoardMembers
            .SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == user.Id, cancellationToken);
        if (member is null)
        {
            member = new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member };
            db.BoardMembers.Add(member);
        }
        else if (member.RemovedAt is null)
        {
            return Problems.Conflict("Already a member", "This user is already a member of the board.");
        }
        else
        {
            member.RemovedAt = null;

            // Their assignments show again, so these cards change. A dialog that was opened before must
            // not save its list of assignees over them.
            var cards = await db.Cards
                .Where(c => c.BoardId == boardId && c.Assignees.Any(a => a.UserId == user.Id))
                .ToListAsync(cancellationToken);
            cards.ForEach(card => card.Version++);
        }

        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(new MemberInfo(user.Id, user.DisplayName, user.Email!, member.Role));
    }

    private static async Task<IResult> RemoveMemberAsync(
        Guid boardId,
        Guid userId,
        TaskBoardDbContext db,
        CancellationToken cancellationToken)
    {
        var member = await db.BoardMembers.SingleOrDefaultAsync(
            m => m.BoardId == boardId && m.UserId == userId && m.RemovedAt == null, cancellationToken);
        if (member is null)
        {
            return TypedResults.NotFound();
        }

        if (member.Role == BoardRole.Owner)
        {
            return Problems.Conflict("The owner stays", "The owner of a board cannot be removed from it.");
        }

        // The card assignments stay, hidden.
        member.RemovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
