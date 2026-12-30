using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Api;

/// <summary>Who is on a Board. Every Member reads them with the Board; only the Owner changes them.</summary>
public sealed class MemberEndpoints : IApiArea
{
    public void Map(RouteGroupBuilder api)
    {
        var members = api.MapBoard().MapGroup("/members");
        members.MapPost("", AddMember);
        members.MapDelete("/{userId:guid}", RemoveMember);
    }

    private static async Task<IResult> AddMember(
        Guid boardId, AddMemberRequest request, HttpContext http, AppDbContext db, UserManager<AppUser> users)
    {
        if (!BoardPermissions.CanManageMembers(http.GetBoardRole()))
            return OwnerOnly();

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
            return Results.Problem("No User has that email.", statusCode: StatusCodes.Status422UnprocessableEntity);

        db.Memberships.Add(new Membership { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
        try
        {
            await db.SaveChangesAsync();
        }
        // The key of a membership, so that this holds even for two requests at once.
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            return Refuse.Conflict("That User is already a Member.");
        }

        return Results.NoContent();
    }

    private static async Task<IResult> RemoveMember(Guid boardId, Guid userId, HttpContext http, AppDbContext db)
    {
        if (!BoardPermissions.CanManageMembers(http.GetBoardRole()))
            return OwnerOnly();

        var membership = await db.Memberships.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
        if (membership is null)
            return Results.NotFound();
        if (!BoardPermissions.CanBeRemoved(membership.Role))
            return Refuse.Conflict("The Owner cannot be removed.");

        // A save that would assign this User comes wholly before, and is undone here, or after, and is refused.
        await using var transaction = await db.LockBoardAsync(boardId);
        await db.UnassignAsync(boardId, userId);
        // Removing undoes a link, so the row goes (ADR-0001). Not Remove: a second request at once would fail.
        await db.Memberships.Where(m => m.BoardId == boardId && m.UserId == userId).ExecuteDeleteAsync();
        await transaction.CommitAsync();
        return Results.NoContent();
    }

    private static IResult OwnerOnly() => Refuse.Forbidden("Only the Owner may add or remove Members.");
}
