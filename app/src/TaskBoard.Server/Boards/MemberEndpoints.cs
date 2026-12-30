using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Boards;

public static class MemberEndpoints
{
    public static void MapMembers(this RouteGroupBuilder board)
    {
        board.MapPost("/members", Add).RequireBoardOwner();
        board.MapDelete("/members/{userId:guid}", Remove).RequireBoardOwner();
    }

    private static async Task<IResult> Add(
        Guid boardId, AddMemberRequest request, UserManager<AppUser> users, AppDbContext db, CancellationToken ct)
    {
        var email = Api.Required(request.Email, 256, "The email address", out var error);
        if (error is not null)
        {
            return error;
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            return Api.Invalid("No user has this email address.");
        }

        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
        {
            return Api.Invalid($"{user.DisplayName} is already a member.");
        }

        db.BoardMembers.Add(new BoardMember { BoardId = boardId, UserId = user.Id, Role = BoardRole.Member });
        await db.SaveChangesAsync(ct);
        return Results.Ok(new MemberDto(user.Id, user.DisplayName, user.Email!, BoardRole.Member));
    }

    private static async Task<IResult> Remove(Guid boardId, Guid userId, AppDbContext db, CancellationToken ct)
    {
        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
        {
            return Results.NotFound();
        }

        if (member.Role == BoardRole.Owner)
        {
            return Api.Invalid("The owner cannot be removed from the board.");
        }

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
