using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Auth;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Members;

internal static class MemberEndpoints
{
    private const string OwnerOnly = "Only the owner of the board can add or remove members.";

    public static void MapMembers(this IEndpointRouteBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/members", AddAsync);
        api.MapDelete("/boards/{boardId:guid}/members/{userId:guid}", RemoveAsync);
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> AddAsync(
        Guid boardId, AddMemberRequest request, ClaimsPrincipal user, BoardDbContext db,
        UserManager<AppUser> users, CancellationToken cancellationToken)
    {
        await using var board = await db.LockBoardAsync(boardId, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardAccess.Allows(board.Role, BoardAction.ManageMembers))
        {
            return Problems.Forbidden(OwnerOnly);
        }

        // No email is sent and no account is created: the person must already exist.
        if (TextRules.Clean(request.Email, 256) is not { } email || await users.FindByEmailAsync(email) is not { } person)
        {
            return Problems.Invalid("No user has that email address.");
        }

        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == person.Id, cancellationToken))
        {
            return Problems.Conflict("That person is already a member of this board.");
        }

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = person.Id, Role = BoardRole.Member });
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult>> RemoveAsync(
        Guid boardId, Guid userId, ClaimsPrincipal user, BoardDbContext db,
        CancellationToken cancellationToken)
    {
        await using var board = await db.LockBoardAsync(boardId, user.Id(), cancellationToken);
        if (board is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardAccess.Allows(board.Role, BoardAction.ManageMembers))
        {
            return Problems.Forbidden(OwnerOnly);
        }

        var member = await db.BoardMembers.SingleOrDefaultAsync(
            m => m.BoardId == boardId && m.UserId == userId, cancellationToken);
        if (member is null)
        {
            return TypedResults.NotFound();
        }

        if (member.Role == BoardRole.Owner)
        {
            return Problems.Invalid("The owner of a board cannot be removed.");
        }

        var cards = await db.Cards
            .Include(c => c.Assignees)
            .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
            .ToListAsync(cancellationToken);
        MemberRules.Unassign(cards, userId);
        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(cancellationToken);
        await board.CommitAsync(cancellationToken);

        return TypedResults.NoContent();
    }
}
