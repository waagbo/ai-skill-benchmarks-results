using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Features.Auth;

public static class UserSeed
{
    private const string Password = "Passw0rd!";

    public static async Task RunAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        await Create(users, "alice@example.test", "Alice Berg");
        await Create(users, "bob@example.test", "Bob Lind");
        await Create(users, "carol@example.test", "Carol Dahl");
    }

    private static async Task Create(UserManager<AppUser> users, string email, string name)
    {
        var result = await users.CreateAsync(new AppUser { UserName = email, Email = email, Name = name }, Password);
        if (!result.Succeeded)
            throw new InvalidOperationException($"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
    }
}
