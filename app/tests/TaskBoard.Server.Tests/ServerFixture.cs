using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;
using TaskBoard.Server.Tests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(ServerFixture))]

namespace TaskBoard.Server.Tests;

/// <summary>The real server, in memory, on a real PostgreSQL in a container. One per test run.</summary>
public sealed class ServerFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _ = Services; // Starts the server, which migrates and seeds.
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _postgres.GetConnectionString());
    }

    /// <summary>A client without a sign-in, which sends the header that every change needs.</summary>
    public HttpClient Anonymous()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    public async Task<HttpClient> SignIn(string name)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(Email(name), DevelopmentSeeder.Password));
        response.EnsureSuccessStatusCode();
        return client;
    }

    public static string Email(string name) => $"{name}@example.test";

    public async Task<T> WithDatabase<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
