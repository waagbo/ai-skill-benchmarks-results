using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Shared;
using TaskBoard.Web.Boards;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Members;

/// <summary>Who is on a board. Only the owner changes it.</summary>
internal static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");
        members.MapPost("", AddAsync);
        members.MapDelete("/{userId:guid}", RemoveAsync);
    }

    private static async Task<Results<Created, NotFound, ForbidHttpResult, ProblemHttpResult>> AddAsync(
        Guid boardId, AddMemberRequest request, ClaimsPrincipal user,
        BoardDbContext db, UserManager<AppUser> users, TimeProvider clock, CancellationToken ct)
    {
        if (await db.OwnerOfAsync(boardId, user.GetUserId(), ct) is not { } ownerId)
            return TypedResults.NotFound();
        if (ownerId != user.GetUserId())
            return TypedResults.Forbid();

        var email = request.Email?.Trim();
        var added = string.IsNullOrEmpty(email) || !TextRules.CanBeLookedUp(email) ? null : await users.FindByEmailAsync(email);
        if (added is null)
            return Problems.Invalid(MemberMessages.UnknownEmail);

        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = added.Id, AddedAt = clock.GetUtcNow() });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Problems.Conflict(MemberMessages.AlreadyMember);
        }

        await transaction.CommitAsync(ct);
        return TypedResults.Created();
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ProblemHttpResult>> RemoveAsync(
        Guid boardId, Guid userId, ClaimsPrincipal user, BoardDbContext db, CancellationToken ct)
    {
        if (await db.OwnerOfAsync(boardId, user.GetUserId(), ct) is not { } ownerId)
            return TypedResults.NotFound();
        if (ownerId != user.GetUserId())
            return TypedResults.Forbid();
        if (userId == ownerId)
            return Problems.Invalid(MemberMessages.OwnerStays);

        // The lock keeps a card from being saved with this person assigned while they are being removed.
        await using var transaction = await db.LockForMemberAsync(boardId, user.GetUserId(), ct);
        if (transaction is null)
            return TypedResults.NotFound();
        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
            return TypedResults.NotFound();

        // Archived cards included. Losing an assignee changes a card, so its version moves on.
        var assigned = db.Cards.Where(c => c.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId));
        var cardIds = await assigned.Select(c => c.Id).ToListAsync(ct);
        await db.Cards.Where(c => cardIds.Contains(c.Id))
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.Version, c => c.Version + 1), ct);
        await db.Set<CardAssignee>().Where(a => a.UserId == userId && cardIds.Contains(a.CardId)).ExecuteDeleteAsync(ct);

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return TypedResults.NoContent();
    }
}
