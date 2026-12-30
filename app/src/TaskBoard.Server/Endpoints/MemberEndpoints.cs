using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using static TaskBoard.Server.Endpoints.EndpointHelpers;

namespace TaskBoard.Server.Endpoints;

/// <summary>Members see who is on the board; only the owner adds and removes people.</summary>
public static class MemberEndpoints
{
    public static void MapMembers(this RouteGroupBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");

        members.MapPost("/", async (Guid boardId, AddMemberRequest request, ClaimsPrincipal principal,
            AppDbContext db, UserManager<AppUser> users) =>
        {
            if (await db.MembershipAsync(boardId, principal) is not { } membership)
            {
                return Results.NotFound();
            }

            if (!membership.IsOwner)
            {
                return Results.Problem("Only the owner can add members.", statusCode: StatusCodes.Status403Forbidden);
            }

            if (await users.FindByEmailAsync(request.Email?.Trim() ?? "") is not { } user)
            {
                return Invalid("There is no user with that email address.");
            }

            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id))
            {
                return Invalid($"{user.DisplayName} is already a member.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id });
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        members.MapDelete("/{userId:guid}", async (Guid boardId, Guid userId, ClaimsPrincipal principal, AppDbContext db) =>
        {
            if (await db.MembershipAsync(boardId, principal) is not { } membership)
            {
                return Results.NotFound();
            }

            if (!membership.IsOwner)
            {
                return Results.Problem("Only the owner can remove members.", statusCode: StatusCodes.Status403Forbidden);
            }

            if (userId == principal.UserId())
            {
                return Invalid("The owner cannot be removed.");
            }

            await using var transaction = await db.Database.BeginTransactionAsync();
            await db.LockBoardAsync(boardId);
            var cardIds = db.Cards.Where(c => c.List.BoardId == boardId).Select(c => c.Id);
            await db.Set<CardAssignee>().Where(a => a.UserId == userId && cardIds.Contains(a.CardId)).ExecuteDeleteAsync();
            await db.BoardMembers.Where(m => m.BoardId == boardId && m.UserId == userId).ExecuteDeleteAsync();
            await transaction.CommitAsync();
            return Results.NoContent();
        });
    }
}
