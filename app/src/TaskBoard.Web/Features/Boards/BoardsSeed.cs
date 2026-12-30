using Microsoft.AspNetCore.Identity;
using TaskBoard.Rules;
using TaskBoard.Web.Data;
using TaskBoard.Web.Data.Seeding;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Web.Features.Boards;

public sealed class BoardsSeed(AppDbContext database, UserManager<User> users) : ISeedStep
{
    public int Order => 200;

    public async Task SeedAsync()
    {
        var board = new Board { Name = SeededBoard.Name };
        board.Memberships.Add(await MembershipAsync("alice@example.test", BoardRole.Owner));
        board.Memberships.Add(await MembershipAsync("bob@example.test", BoardRole.Member));
        database.Boards.Add(board);
        await database.SaveChangesAsync();
    }

    private async Task<Membership> MembershipAsync(string email, BoardRole role)
    {
        var user = await users.FindByEmailAsync(email)
            ?? throw new InvalidOperationException($"Seeding the Board needs the User {email}.");
        return new Membership { UserId = user.Id, Role = role };
    }
}
