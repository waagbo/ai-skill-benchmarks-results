using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Tests.AppFixture))]

namespace TaskBoard.Tests;

/// <summary>The server in the Development environment on a fresh, seeded PostgreSQL. Needs Docker.</summary>
public sealed class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _database.GetConnectionString());
    }

    public HttpClient CreateApiClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(Api.CsrfHeader, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string name)
    {
        var client = CreateApiClient();
        var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest($"{name}@example.test", "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.DisposeAsync();
    }
}
