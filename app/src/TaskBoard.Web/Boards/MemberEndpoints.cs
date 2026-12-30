using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Auth;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Boards;

public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this RouteGroupBuilder api)
    {
        var members = api.MapGroup("/boards/{boardId:guid}/members");
        members.MapPost("/", AddAsync);
        members.MapPut("/{memberId:guid}/role", SetRoleAsync);
        members.MapDelete("/{memberId:guid}", RemoveAsync);
    }

    private static Task<IResult> AddAsync(
        Guid boardId,
        AddMemberRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        UserManager<AppUser> users,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async board =>
        {
            if (board.OwnerId != user.UserId())
            {
                return Refusals.OwnerOnly();
            }

            if (!CanBeGiven(request.Role))
            {
                return NoSuchRole();
            }

            var added = await users.FindByTypedEmailAsync(request.Email);
            if (added is null)
            {
                return Problems.Of(StatusCodes.Status404NotFound, ErrorCodes.UnknownUser,
                    "No user has this email address.");
            }

            if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id, cancellation))
            {
                return Refusals.Conflict(ErrorCodes.AlreadyMember, "This person is already on the board.");
            }

            // Someone who is back is on their old cards again. That changes those cards, so a dialog that was
            // opened without them is refused and cannot take them off.
            await db.Cards
                .Where(c => c.BoardId == boardId && c.Assignees.Any(a => a.UserId == added.Id))
                .ExecuteUpdateAsync(
                    update => update.SetProperty(c => c.Version, c => c.Version + 1), cancellation);

            db.BoardMembers.Add(new BoardMember
            {
                BoardId = boardId,
                UserId = added.Id,
                IsViewer = request.Role == BoardRole.Viewer,
            });
            return Results.NoContent();
        }, cancellation);

    // Assignments are not touched: a card can be assigned to a viewer.
    private static Task<IResult> SetRoleAsync(
        Guid boardId,
        Guid memberId,
        SetRoleRequest request,
        ClaimsPrincipal user,
        AppDbContext db,
        CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async board =>
        {
            if (board.OwnerId != user.UserId())
            {
                return Refusals.OwnerOnly();
            }

            if (memberId == board.OwnerId)
            {
                return Problems.Invalid("The role of the owner cannot be changed.");
            }

            if (request.Role is not { } role || !CanBeGiven(role))
            {
                return NoSuchRole();
            }

            var member = await db.BoardMembers.SingleOrDefaultAsync(
                m => m.BoardId == boardId && m.UserId == memberId, cancellation);
            if (member is null)
            {
                return Refusals.NotFound("This person is no longer on this board.");
            }

            member.IsViewer = role == BoardRole.Viewer;
            return Results.NoContent();
        }, cancellation);

    private static bool CanBeGiven(BoardRole role) => role is BoardRole.Editor or BoardRole.Viewer;

    private static IResult NoSuchRole() => Problems.Invalid("A member is an editor or a viewer.");

    private static Task<IResult> RemoveAsync(
        Guid boardId, Guid memberId, ClaimsPrincipal user, AppDbContext db, CancellationToken cancellation) =>
        db.ChangeBoardAsync(boardId, user.UserId(), async board =>
        {
            if (board.OwnerId != user.UserId())
            {
                return Refusals.OwnerOnly();
            }

            if (memberId == board.OwnerId)
            {
                return Problems.Invalid("The owner cannot be removed.");
            }

            // Their assignments stay stored and are not shown, so adding them again brings them back.
            var member = await db.BoardMembers.SingleOrDefaultAsync(
                m => m.BoardId == boardId && m.UserId == memberId, cancellation);
            if (member is not null)
            {
                db.BoardMembers.Remove(member);
            }

            return Results.NoContent();
        }, cancellation);
}
