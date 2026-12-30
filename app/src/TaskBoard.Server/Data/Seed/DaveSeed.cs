using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data.Seed;

/// <summary>
/// Dave, the Viewer of <c>FOLLOW-UP.md</c>. He is not an <see cref="ISeedStep"/>, which only an empty database gets:
/// one that already has data gets him too, if it has no User with his email. Once that User exists, nothing here
/// touches him or his Memberships again.
/// </summary>
public static class DaveSeed
{
    public static async Task AddIfMissingAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByEmailAsync(UserSeed.Dave) is not null)
            return;

        var db = services.GetRequiredService<AppDbContext>();
        // Together, so that he is never left on no Board because the second part failed.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var dave = await UserSeed.CreateAsync(users, UserSeed.Dave, "Dave Holm");

        var boards = await db.Boards
            .Where(b => b.Name == BoardSeed.WebsiteRelaunch && b.DeletedAt == null)
            .Where(b => b.Members.Any(m => m.Role == BoardRole.Owner && m.User.Email == UserSeed.Alice))
            .Select(b => b.Id)
            .ToListAsync();
        db.Memberships.AddRange(boards.Select(boardId =>
            new Membership { BoardId = boardId, UserId = dave.Id, Role = BoardRole.Viewer }));
        await db.SaveChangesAsync();

        await transaction.CommitAsync();
    }
}
