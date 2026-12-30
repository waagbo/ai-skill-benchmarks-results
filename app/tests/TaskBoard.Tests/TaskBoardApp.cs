using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using TaskBoard.Web.Data;
using Testcontainers.PostgreSql;

namespace TaskBoard.Tests;

/// <summary>The real server on a real, empty PostgreSQL, seeded as in development. Needs Docker.</summary>
public sealed class TaskBoardApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        StartServer();
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _database.GetConnectionString());
    }

    public HttpClient CreateAnonymousClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Client, "tests");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string name)
    {
        var client = CreateAnonymousClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest($"{name}@example.test", SeedData.Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
