using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Assignees;
using TaskBoard.Web.Features.Boards;
using TaskBoard.Web.Features.Users;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Members;

/// <summary>Adding and removing a Board's Members. Who the Members are is part of the Board view.</summary>
public sealed class MembersFeature : IFeature
{
    public void MapEndpoints(RouteGroupBuilder api)
    {
        var board = api.MapBoardGroup();
        board.MapPost("/members", AddAsync);
        board.MapDelete("/members/{userId:guid}", RemoveAsync);
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddMemberRequest request, HttpContext context, AppDbContext database, UserManager<User> users,
        CancellationToken cancellationToken)
    {
        if (!context.BoardAccess().Role.MayManageMembers())
        {
            return Problems.OwnerOnly();
        }

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email))
        {
            return Problems.Invalid("Enter an email address.");
        }

        // No address holds control characters, and the database refuses some of them.
        var user = email.Any(char.IsControl) ? null : await users.FindByEmailAsync(email);
        if (user is null)
        {
            return Problems.Invalid("No User has that email address.");
        }

        database.Memberships.Add(new Membership { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // The key of a Membership is the Board and the User, so this User already belongs.
            return Problems.Conflict($"{user.Name} is already a Member of this Board.");
        }

        return Results.Ok(new BoardMember(user.Id, user.Name, BoardRole.Member));
    }

    // Removing a Member is this one operation. Whatever goes with it belongs here, in the one change to the Board,
    // so that all of it happens or none of it.
    private static async Task<IResult> RemoveAsync(
        Guid boardId, Guid userId, HttpContext context, AppDbContext database, CancellationToken cancellationToken)
    {
        if (!context.BoardAccess().Role.MayManageMembers())
        {
            return Problems.OwnerOnly();
        }

        // A save that assigns them checks their Membership in its own turn, so it happens wholly before this, and is
        // undone here, or wholly after, and is refused.
        var refusal = await database.ChangeBoardAsync(context.BoardAccess(), async () =>
        {
            var membership = await database.Memberships.FindAsync([boardId, userId], cancellationToken);
            if (membership is null)
            {
                return Problems.NotFound();
            }

            if (!membership.Role.MayBeRemoved())
            {
                return Problems.Conflict("The Owner can't be removed.");
            }

            await database.UnassignAsync(boardId, userId, cancellationToken);
            database.Memberships.Remove(membership);
            return null;
        }, cancellationToken);

        return refusal ?? Results.NoContent();
    }
}
