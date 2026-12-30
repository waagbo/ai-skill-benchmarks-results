using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using TaskBoard.Shared;
using TaskBoard.Shared.Auth;
using Testcontainers.PostgreSql;

namespace TaskBoard.Api.Tests;

/// <summary>
/// The web host on its own freshly seeded database. Use as <c>IClassFixture&lt;TaskBoardApp&gt;</c>.
/// All databases live in one throwaway PostgreSQL container on a random port.
/// </summary>
public class TaskBoardApp : WebApplicationFactory<Program>
{
    public const string Password = "Passw0rd!";
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    // Testcontainers removes the container when the test process ends.
    private static readonly Lazy<PostgreSqlContainer> Postgres = new(() =>
    {
        var container = new PostgreSqlBuilder("postgres:18.6").Build();
        container.StartAsync().GetAwaiter().GetResult();
        return container;
    });

    private readonly string _database;

    public TaskBoardApp() : this($"test_{Guid.NewGuid():N}") { }

    private TaskBoardApp(string database) => _database = database;

    /// <summary>A second host on the same database, as after a restart.</summary>
    public TaskBoardApp Restart() => new(_database);

    /// <summary>For a test that has to hold its own transaction open against the host's database.</summary>
    public string ConnectionString =>
        new NpgsqlConnectionStringBuilder(Postgres.Value.GetConnectionString()) { Database = _database }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:taskboard", ConnectionString);

    /// <summary>A client that sends the header the API requires on changes, and keeps cookies.</summary>
    public HttpClient CreateApiClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(Csrf.HeaderName, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string email = Alice)
    {
        var client = CreateApiClient();
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new SignInRequest(email, Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
