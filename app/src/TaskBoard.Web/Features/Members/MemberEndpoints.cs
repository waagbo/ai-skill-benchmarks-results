using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;
using TaskBoard.Web.Features.Boards;

namespace TaskBoard.Web.Features.Members;

public static class MemberEndpoints
{
    /// <param name="board">The group behind the membership check.</param>
    public static void MapMembers(this RouteGroupBuilder board)
    {
        board.MapPost("/members", AddAsync).AddEndpointFilter<OwnerOnly>();
        board.MapDelete("/members/{userId:guid}", RemoveAsync).AddEndpointFilter<OwnerOnly>();
    }

    private static async Task<IResult> AddAsync(
        Guid boardId, AddMemberRequest request, UserManager<User> users, AppDbContext db, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
        if (user is null)
            return Refuse.Invalid("There is no user with that email address.");
        if (await db.BoardMembers.AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id, ct))
            return Refuse.Invalid("That person is already a member.");

        db.BoardMembers.Add(new() { BoardId = boardId, UserId = user.Id });
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }

    private static async Task<IResult> RemoveAsync(Guid boardId, Guid userId, AppDbContext db, CancellationToken ct)
    {
        var member = await db.BoardMembers.SingleOrDefaultAsync(m => m.BoardId == boardId && m.UserId == userId, ct);
        if (member is null)
            return Results.NotFound();
        if (await db.Boards.AnyAsync(b => b.Id == boardId && b.OwnerId == userId, ct))
            return Refuse.Invalid("The owner cannot be removed.");

        // Every card of the board, archived ones and those of removed lists included.
        var cards = await db.Cards
            .Where(c => c.List.BoardId == boardId && c.Assignees.Any(a => a.UserId == userId))
            .Include(c => c.Assignees.Where(a => a.UserId == userId))
            .ToListAsync(ct);
        foreach (var card in cards)
        {
            db.RemoveRange(card.Assignees);
            card.Version++;
        }

        db.BoardMembers.Remove(member);
        await db.SaveChangesAsync(ct);
        return Results.NoContent();
    }
}
