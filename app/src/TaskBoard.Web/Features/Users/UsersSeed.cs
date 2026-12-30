using Microsoft.AspNetCore.Identity;
using TaskBoard.Web.Data.Seeding;

namespace TaskBoard.Web.Features.Users;

public sealed class UsersSeed(UserManager<User> users) : ISeedStep
{
    public int Order => 100;

    public async Task SeedAsync()
    {
        await AddAsync("alice@example.test", "Alice Berg");
        await AddAsync("bob@example.test", "Bob Lind");
        await AddAsync("carol@example.test", "Carol Dahl");
    }

    private async Task AddAsync(string email, string name)
    {
        var result = await users.CreateAsync(new User { UserName = email, Email = email, Name = name }, "Passw0rd!");
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Seeding {email} failed: {string.Join(" ", result.Errors.Select(error => error.Description))}");
        }
    }
}
