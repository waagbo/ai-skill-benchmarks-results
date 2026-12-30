using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Server.Features.Members;

public static class MemberEndpoints
{
    public static void MapMembers(this RouteGroupBuilder api)
    {
        api.MapPost("/boards/{boardId:guid}/members", AddAsync);
        api.MapDelete("/boards/{boardId:guid}/members/{userId:guid}", RemoveAsync);
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> AddAsync(
        Guid boardId, AddMemberRequest request, BoardAccess access, AppDbContext db, UserManager<AppUser> users,
        CancellationToken ct)
    {
        await using var transaction = await access.LockAsync(boardId, ct);
        var board = await access.Boards.SingleOrDefaultAsync(b => b.Id == boardId, ct);
        if (board is null)
            return TypedResults.NotFound();
        if (!BoardPermissions.Allows(access.RoleOn(board), BoardAction.ManageMembers))
            return TypedResults.Forbid();

        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null)
            return Validation.Problem(nameof(request.Email), "There is no user with that email address.");
        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
            return Validation.Problem(nameof(request.Email), $"{user.Name} is already a member.");

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }

    private static async Task<Results<NoContent, NotFound, ForbidHttpResult, ValidationProblem>> RemoveAsync(
        Guid boardId, Guid userId, BoardAccess access, AppDbContext db, CancellationToken ct)
    {
        await using var transaction = await access.LockAsync(boardId, ct);
        var board = await access.Boards.SingleOrDefaultAsync(b => b.Id == boardId, ct);
        if (board is null)
            return TypedResults.NotFound();
        if (!BoardPermissions.Allows(access.RoleOn(board), BoardAction.ManageMembers))
            return TypedResults.Forbid();
        if (userId == board.OwnerId)
            return Validation.Problem(nameof(userId), "The owner cannot be removed.");

        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
            return TypedResults.NotFound();

        var assigned = await access.Cards
            .Where(c => c.List.BoardId == boardId && c.Assignees.Any(u => u.Id == userId))
            .Include(c => c.Assignees)
            .ToListAsync(ct);
        foreach (var card in assigned)
        {
            card.Assignees.RemoveAll(u => u.Id == userId);
            card.Version++;
        }

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return TypedResults.NoContent();
    }
}
