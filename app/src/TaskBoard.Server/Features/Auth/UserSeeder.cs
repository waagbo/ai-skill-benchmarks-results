using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Auth;

public sealed class UserSeeder(UserManager<AppUser> users) : ISeeder
{
    public int Order => 0;

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        (string Email, string Name)[] seeded =
        [
            ("alice@example.test", "Alice Berg"),
            ("bob@example.test", "Bob Lind"),
            ("carol@example.test", "Carol Dahl"),
        ];

        foreach (var (email, name) in seeded)
        {
            var result = await users.CreateAsync(new AppUser { UserName = email, Email = email, Name = name }, "Passw0rd!");
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Seeding {email} failed: {string.Join(" ", result.Errors.Select(error => error.Description))}");
            }
        }
    }
}
