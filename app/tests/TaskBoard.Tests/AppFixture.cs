using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Tests.AppFixture))]

namespace TaskBoard.Tests;

/// <summary>The real server on a real, seeded PostgreSQL. Needs Docker.</summary>
public sealed class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        // Start the server here, once. Tests run in parallel and would otherwise race to do it.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _postgres.GetConnectionString());
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public HttpClient Anonymous()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.CsrfName, ApiHeaders.CsrfValue);
        return client;
    }

    public async Task<HttpClient> SignInAsync(string email)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
