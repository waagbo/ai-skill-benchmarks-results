using Microsoft.AspNetCore.Identity;

namespace TaskBoard.Server.Data.Seed;

/// <summary>The Users of <c>TASK.md</c>.</summary>
public sealed class UserSeed : ISeedStep
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";
    public const string Password = "Passw0rd!";

    public int Order => 100;

    public async Task SeedAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<AppUser>>();
        foreach (var (email, name) in new[] { (Alice, "Alice Berg"), (Bob, "Bob Lind"), (Carol, "Carol Dahl") })
        {
            var user = new AppUser { UserName = email, Email = email, DisplayName = name };
            var result = await users.CreateAsync(user, Password);
            if (!result.Succeeded)
                throw new InvalidOperationException($"Could not seed {email}: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }
    }
}
