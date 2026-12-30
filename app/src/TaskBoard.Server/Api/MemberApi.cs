using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class MemberApi
{
    public static void MapMembers(this WebApplication app)
    {
        var members = app.MapGroup("/api/boards/{boardId:guid}/members");

        members.MapPost("/", (Guid boardId, AddMemberRequest request, ClaimsPrincipal user, BoardChanges changes,
            UserManager<AppUser> users) => changes.Run(boardId, user, async db =>
        {
            var added = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (added is null) return Problems.Invalid("There is no user with this email address.");
            if (await db.Members.AnyAsync(m => m.BoardId == boardId && m.UserId == added.Id))
                return Problems.Conflict($"{added.Name} is already a member.");
            db.Members.Add(new BoardMember { BoardId = boardId, UserId = added.Id, Role = BoardRole.Member });
            return Results.Ok(new CreatedResponse(added.Id));
        }, ownerOnly: true));

        members.MapDelete("/{userId:guid}", (Guid boardId, Guid userId, ClaimsPrincipal user, BoardChanges changes) =>
            changes.Run(boardId, user, async db =>
            {
                var member = await db.Members.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId);
                if (member is null) return Problems.NotFound("The member");
                if (member.Role == BoardRole.Owner) return Problems.Conflict("The owner cannot be removed.");
                db.Members.Remove(member);
                return Results.NoContent();
            }, ownerOnly: true));
    }
}
