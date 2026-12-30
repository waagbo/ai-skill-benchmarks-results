using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Server.Features.Auth;
using TaskBoard.Server.Features.Boards;
using TaskBoard.Server.Features.Cards;
using TaskBoard.Shared.Members;

namespace TaskBoard.Server.Features.Members;

public static class MemberEndpoints
{
    public static void MapMemberEndpoints(this IEndpointRouteBuilder routes)
    {
        var members = routes.MapBoardGroup().MapGroup("/members");
        members.MapPost("", AddMember).RequireOwner();
        members.MapDelete("/{userId:guid}", RemoveMember).RequireOwner();
    }

    private static async Task<IResult> AddMember(
        Guid boardId, AddMemberRequest request, UserManager<AppUser> users, AppDbContext db)
    {
        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email))
            return Refused("Enter an email address.");
        if (await users.FindByEmailAsync(email) is not { } user)
            return Refused("No user has that email address.");

        if (!await db.Set<BoardMember>().AnyAsync(m => m.BoardId == boardId && m.UserId == user.Id))
        {
            db.Add(new BoardMember { BoardId = boardId, UserId = user.Id });
            await db.SaveChangesAsync();
        }

        return Results.NoContent();

        static IResult Refused(string message) =>
            Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = [message] });
    }

    /// <summary>Ends the membership and unassigns the Member from every Card of the Board, Archived Cards too.</summary>
    private static async Task<IResult> RemoveMember(Guid boardId, Guid userId, AppDbContext db)
    {
        while (true)
        {
            if (await db.Set<Board>().AnyAsync(b => b.Id == boardId && b.OwnerId == userId))
            {
                return Results.ValidationProblem(
                    new Dictionary<string, string[]> { ["userId"] = ["The owner cannot be removed."] });
            }

            await using var transaction = await db.Database.BeginTransactionAsync();

            // Locked first, so that no Save can assign the Member from here on.
            if (await db.LockMemberAsync(boardId, userId) is not { } member)
                return Results.NotFound();

            var assignments = await db.Set<CardAssignee>()
                .Where(a => a.BoardId == boardId && a.UserId == userId)
                .ToListAsync();
            var cardIds = assignments.Select(a => a.CardId).ToList();
            foreach (var card in await db.Set<Card>().Where(c => cardIds.Contains(c.Id)).ToListAsync())
                card.Changed();

            try
            {
                // The Cards first: a Save locks its Card before it touches the assignments.
                await db.SaveChangesAsync();
                db.RemoveRange(assignments);
                db.Remove(member);
                await db.SaveChangesAsync();
            }
            // A Card was changed, or an assignment ended by a Save, since it was read.
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                continue;
            }

            await transaction.CommitAsync();
            return Results.NoContent();
        }
    }
}
