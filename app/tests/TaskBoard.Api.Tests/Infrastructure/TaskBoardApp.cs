using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>
/// The server against its own empty database. Runs in the "Testing" environment, so nothing is seeded:
/// tests make the Users (and, through the API, the data) they need.
/// </summary>
public class TaskBoardApp(PostgresServer postgres) : WebApplicationFactory<Program>
{
    /// <summary>The password of the seeded Users and of the Users that tests create.</summary>
    public const string Password = "Passw0rd!";

    public string ConnectionString { get; init; } = postgres.NewDatabaseConnectionString();

    protected virtual string EnvironmentName => "Testing";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);
        builder.UseSetting("ConnectionStrings:taskboard", ConnectionString);
        builder.ConfigureLogging(logging => logging.SetMinimumLevel(LogLevel.Warning));
    }

    /// <summary>A client that behaves like the browser app: it keeps cookies and sends the anti-forgery header.</summary>
    public HttpClient CreateBrowser(string address = "https://localhost")
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri(address),
            AllowAutoRedirect = false,
        });
        client.DefaultRequestHeaders.Add(ApiHeaders.AntiForgery, ApiHeaders.AntiForgeryValue);
        return client;
    }

    /// <summary>A new User with <see cref="Password"/>. The API has no registration, so this goes to Identity.</summary>
    public async Task<UserDto> CreateUserAsync(string name = "Test User", string? email = null)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        email ??= $"{Guid.NewGuid():N}@example.test";
        var user = new AppUser { UserName = email, Email = email, DisplayName = name };
        var result = await users.CreateAsync(user, Password);
        Assert.True(result.Succeeded);
        return user.ToDto();
    }

    public async Task<HttpClient> SignInAsync(string email, string password = Password)
    {
        var client = CreateBrowser();
        var response = await client.PostAsJsonAsync("/api/session", new SignInRequest(email, password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

/// <summary>The server in "Development", where an empty database is seeded.</summary>
public sealed class SeededTaskBoardApp(PostgresServer postgres) : TaskBoardApp(postgres)
{
    protected override string EnvironmentName => "Development";
}
