using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Api.Tests;

public static class TestUsers
{
    /// <summary>
    /// A User of the test's own, for tests that lock, rename or add to one. There is no registration
    /// in the API, so this is the one place where tests arrange data from inside the server.
    /// </summary>
    public static async Task<string> CreateUserAsync(this AppFactory app, string name = "Test User")
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var email = $"{Guid.NewGuid():N}@example.test";
        var result = await users.CreateAsync(new User { UserName = email, Email = email, Name = name }, ClientExtensions.SeedPassword);
        Assert.True(result.Succeeded);
        return email;
    }
}
