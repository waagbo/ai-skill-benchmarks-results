using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Server.Data.Seed;

/// <summary>
/// Dave of <c>FOLLOW-UP.md</c>, a Viewer of the Website relaunch Boards that Alice owns. Unlike the other steps this
/// one also runs on a database that has data, so it does nothing once there is a Dave: a removed Dave stays removed.
/// </summary>
public sealed class DaveSeed : ISeedStep
{
    public int Order => 600;

    public async Task SeedAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByEmailAsync(UserSeed.Dave) is not null)
            return;

        var dave = await UserSeed.CreateAsync(users, UserSeed.Dave, "Dave Holm");

        var db = services.GetRequiredService<AppDbContext>();
        var boards = await db.Boards
            .Where(b => b.Name == BoardSeed.WebsiteRelaunch && b.DeletedAt == null
                && b.Members.Any(m => m.Role == BoardRole.Owner && m.User.Email == UserSeed.Alice))
            .Select(b => b.Id)
            .ToListAsync();
        db.Memberships.AddRange(boards.Select(boardId =>
            new Membership { BoardId = boardId, UserId = dave.Id, Role = BoardRole.Viewer }));
    }
}
