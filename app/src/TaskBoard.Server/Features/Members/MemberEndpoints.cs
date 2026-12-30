using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Members;
using TaskBoard.Rules.Boards;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Assignees;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Members;

/// <summary>Adding and removing Members. Who they are comes with the Board itself.</summary>
public sealed class MemberEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var members = api.MapBoard().MapGroup("/members").RequireBoardAccess(BoardAction.Manage);
        members.MapPost("", AddAsync);
        members.MapDelete("/{userId:guid}", RemoveAsync);
    }

    private static async Task<IResult> AddAsync(Guid boardId, AddMemberRequest request, UserManager<AppUser> users, AppDbContext database, CancellationToken cancellationToken)
    {
        var email = request.Email?.Trim() ?? "";
        if (email.Length == 0)
        {
            return Refuse(StatusCodes.Status400BadRequest, "Enter an email address.");
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            return Refuse(StatusCodes.Status400BadRequest, $"No user has the email address {email}.");
        }

        // So that adds of the same User at the same time are refused like any later one.
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        if (await database.Memberships.AnyAsync(membership => membership.BoardId == boardId && membership.UserId == user.Id, cancellationToken))
        {
            return Refuse(StatusCodes.Status409Conflict, $"{user.Name} is already a member of this board.");
        }

        database.Memberships.Add(new Membership { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, Guid userId, AppDbContext database, CancellationToken cancellationToken)
    {
        await using var transaction = await database.BeginCardChangeAsync(boardId, cancellationToken);
        var membership = await database.Memberships.FindAsync([boardId, userId], cancellationToken);
        if (membership is null)
        {
            return Results.NotFound();
        }

        if (!BoardAccess.CanBeRemoved(membership.Role))
        {
            return Refuse(StatusCodes.Status409Conflict, "The owner cannot be removed from the board.");
        }

        database.Memberships.Remove(membership);
        await database.UnassignAsync(boardId, userId, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static IResult Refuse(int status, string message) => Results.Problem(message, statusCode: status);
}
