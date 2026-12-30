using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class MemberAndLabelEndpoints
{
    public static void MapMembersAndLabels(this IEndpointRouteBuilder api)
    {
        var board = api.MapGroup("/boards/{boardId:guid}");

        // Only the owner manages who belongs to the board.
        board.MapPost("/members", async (
            Guid boardId, AddMemberRequest request, AppDbContext db, UserManager<AppUser> users,
            ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindRoleAsync(boardId, user, cancellation) is not { } role)
            {
                return Results.NotFound();
            }

            if (role != BoardRole.Owner)
            {
                return Results.Forbid();
            }

            var added = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (added is null)
            {
                return Validation.Invalid("email", "There is no user with that email address.");
            }

            await using var transaction = await db.LockBoardAsync(boardId, cancellation);
            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id, cancellation))
            {
                return Validation.Invalid("email", $"{added.DisplayName} is already a member.");
            }

            db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = added.Id, Role = BoardRole.Member });
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Results.NoContent();
        });

        board.MapDelete("/members/{userId:guid}", async (
            Guid boardId, Guid userId, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindRoleAsync(boardId, user, cancellation) is not { } role)
            {
                return Results.NotFound();
            }

            if (role != BoardRole.Owner)
            {
                return Results.Forbid();
            }

            await using var transaction = await db.LockBoardAsync(boardId, cancellation);
            var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, cancellation);
            if (member is null)
            {
                return Results.NotFound();
            }

            if (member.Role == BoardRole.Owner)
            {
                return Validation.Invalid("userId", "The owner cannot be removed.");
            }

            db.BoardMembers.Remove(member);
            await db.SaveChangesAsync(cancellation);
            // Someone without access to the board must not stay assigned to its cards.
            await db.Set<CardAssignee>()
                .Where(a => a.UserId == userId && a.Card.List.BoardId == boardId)
                .ExecuteDeleteAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Results.NoContent();
        });

        board.MapPost("/labels", async (
            Guid boardId, CreateLabelRequest request, AppDbContext db, ClaimsPrincipal user, CancellationToken cancellation) =>
        {
            if (await db.FindRoleAsync(boardId, user, cancellation) is null)
            {
                return Results.NotFound();
            }

            if (!Validation.TryClean(request.Name, Limits.LabelName, out var name))
            {
                return Validation.Invalid("name", $"Enter a name of at most {Limits.LabelName} characters.");
            }

            if (!Enum.IsDefined(request.Color))
            {
                return Validation.Invalid("color", "Unknown colour.");
            }

            await using var transaction = await db.LockBoardAsync(boardId, cancellation);
            var lower = name.ToLower();
            if (await db.Labels.AnyAsync(l => l.BoardId == boardId && l.Name.ToLower() == lower, cancellation))
            {
                return Validation.Invalid("name", "The board already has a label with that name.");
            }

            var label = new Label { BoardId = boardId, Name = name, Color = request.Color };
            db.Labels.Add(label);
            await db.SaveChangesAsync(cancellation);
            await transaction.CommitAsync(cancellation);
            return Results.Ok(new LabelDto(label.Id, label.Name, label.Color));
        });
    }
}
