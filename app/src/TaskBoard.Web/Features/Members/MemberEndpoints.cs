using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Members;

public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this IEndpointRouteBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");
        members.MapPost("/", AddAsync);
        members.MapDelete("/{userId:guid}", RemoveAsync);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem, ProblemHttpResult>> AddAsync(
        Guid boardId, AddMemberRequest request, BoardAccess access, AppDbContext db, UserManager<AppUser> users, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanManageMembers(role))
        {
            return TypedResults.Forbid();
        }

        var email = request.Email?.Trim() ?? "";
        if (email.Length is 0 or > 256 || !TextRules.IsStorable(email) || await users.FindByEmailAsync(email) is not { } user)
        {
            return Validation.Problem("No user has that email address.", "email");
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        if (await db.Set<Membership>().AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
        {
            return TypedResults.Problem($"{user.DisplayName} is already a member.", statusCode: StatusCodes.Status409Conflict);
        }

        db.Set<Membership>().Add(new Membership { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> RemoveAsync(
        Guid boardId, Guid userId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        if (await access.RoleAsync(boardId, ct) is not { } role)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanManageMembers(role))
        {
            return TypedResults.Forbid();
        }

        await using var transaction = await db.LockBoardAsync(access, boardId, ct);
        if (transaction is null)
        {
            return TypedResults.NotFound();
        }

        var membership = await db.Set<Membership>().SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (membership is null)
        {
            return TypedResults.NotFound();
        }

        if (!BoardPermissions.CanBeRemoved(membership.Role))
        {
            return TypedResults.Problem("The owner cannot be removed.", statusCode: StatusCodes.Status409Conflict);
        }

        var cards = await db.Cards
            .Include(card => card.Assignees)
            .Where(card => card.List.BoardId == boardId && card.Assignees.Any(a => a.UserId == userId))
            .ToListAsync(ct);
        foreach (var card in cards)
        {
            card.Assignees.RemoveAll(a => a.UserId == userId);
            card.Version++;
        }

        db.Remove(membership);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
