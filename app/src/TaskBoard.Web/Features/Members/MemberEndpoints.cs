using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Entities;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Members;

/// <summary>The Owner changing who is on the Board. Who is on it comes with the Board itself.</summary>
internal sealed class MemberEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes)
    {
        routes.Board.MapPost("/members", Add);
        routes.Board.MapDelete("/members/{userId}", Remove);
    }

    private static async Task<IResult> Add(AddMemberRequest request, BoardMember member, UserManager<AppUser> users, AppDbContext db)
    {
        if (!member.IsOwner)
        {
            return Results.Forbid();
        }

        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email))
        {
            return Refused("Enter an email address.");
        }

        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            return Refused($"There is no user with the email address {email}.");
        }

        var alreadyThere = $"{user.DisplayName} is already on the board.";
        if (await db.Memberships.AnyAsync(m => m.BoardId == member.BoardId && m.UserId == user.Id))
        {
            return Refused(alreadyThere);
        }

        db.Memberships.Add(new Membership { BoardId = member.BoardId, UserId = user.Id, Role = BoardRole.Member });
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException e) when (e.IsUniqueViolation())
        {
            // Added by another request since the check above.
            return Refused(alreadyThere);
        }

        return Results.NoContent();
    }

    /// <summary>Takes a Member off the Board and off all its Cards. Removing someone who is not on it does nothing.</summary>
    private static async Task<IResult> Remove(string userId, BoardMember member, AppDbContext db)
    {
        if (!member.IsOwner)
        {
            return Results.Forbid();
        }

        // Only the Owner gets this far, so this is the Owner.
        if (userId == member.UserId)
        {
            return Refused("The owner cannot be removed from the board.");
        }

        // The database retries failed operations, so a transaction has to be run as one.
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();

            // The membership goes first: a Save that is assigning this User holds its row until it is done,
            // so what it assigned is visible to the statements below.
            await db.Memberships.Where(m => m.BoardId == member.BoardId && m.UserId == userId).ExecuteDeleteAsync();

            // Archived Cards and Cards of removed Lists included.
            var assigned = db.Cards.Where(c => c.List.BoardId == member.BoardId && c.Assignees.Any(a => a.Id == userId));
            // Raising the Version first also locks the Cards against concurrent saves.
            await assigned.ExecuteUpdateAsync(set => set.SetProperty(c => c.Version, c => c.Version + 1));
            foreach (var card in await assigned.Include(c => c.Assignees.Where(a => a.Id == userId)).ToListAsync())
            {
                card.Assignees.Clear();
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        });
        return Results.NoContent();
    }

    private static IResult Refused(string message) => Refusals.Invalid("email", message);
}
