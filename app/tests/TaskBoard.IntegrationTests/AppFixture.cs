using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskBoard.Server.Data;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.IntegrationTests.AppFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>
/// The real server on a real PostgreSQL in Docker, started once for all tests, seeded as in Development.
/// Tests that change data make their own boards and users, so they do not disturb each other.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    public const string Password = "Passw0rd!";

    // The image Aspire 17 starts.
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.6").Build();

    public WebApplicationFactory<Program> App { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        App = CreateApp();
        _ = App.Server;
    }

    public async ValueTask DisposeAsync()
    {
        await App.DisposeAsync();
        await _database.DisposeAsync();
    }

    public WebApplicationFactory<Program> CreateApp(
        string environment = "Development",
        string? databaseName = null,
        Action<IWebHostBuilder>? configure = null) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment(environment);
            host.UseSetting("ConnectionStrings:taskboard", ConnectionString(databaseName));
            configure?.Invoke(host);
        });

    public string ConnectionString(string? databaseName = null) =>
        databaseName is null
            ? _database.GetConnectionString()
            : new NpgsqlConnectionStringBuilder(_database.GetConnectionString()) { Database = databaseName }.ConnectionString;

    /// <summary>A browser-like client: it keeps cookies and sends the header that changes need.</summary>
    public static HttpClient Anonymous(WebApplicationFactory<Program> app)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string email)
    {
        var client = Anonymous(App);
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return client;
    }

    public Task<HttpClient> AliceAsync() => SignInAsync("alice@example.test");

    public Task<HttpClient> BobAsync() => SignInAsync("bob@example.test");

    public Task<HttpClient> CarolAsync() => SignInAsync("carol@example.test");

    public async Task<string> CreateUserAsync()
    {
        await using var scope = App.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"user-{Guid.NewGuid():N}@example.test";
        var result = await users.CreateAsync(new AppUser { UserName = email, Email = email, DisplayName = "Test Person" }, Password);
        Assert.True(result.Succeeded);
        return email;
    }

    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = App.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
