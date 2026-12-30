using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Auth;
using TaskBoard.IntegrationTests.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoardApp))]

namespace TaskBoard.IntegrationTests.Infrastructure;

/// <summary>The real server on a real PostgreSQL, seeded as in Development. One instance serves all tests.</summary>
public sealed class TaskBoardApp : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";
    public const string Password = "Passw0rd!";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        // Start the server here: tests running in parallel would otherwise race to start and seed it.
        _ = Server;
    }

    /// <summary>A second server on the same database, as after a restart.</summary>
    public WebApplicationFactory<Program> Restart() => new RestartedApp(_postgres.GetConnectionString());

    /// <summary>A client with its own cookies that has not signed in.</summary>
    public HttpClient CreateAnonymousClient() => CreateClient();

    /// <summary>A signed-in client that sends the anti-forgery token on every request.</summary>
    public async Task<HttpClient> SignInAsync(string email, string password = Password)
    {
        var client = CreateClient();
        await client.UseFreshAntiforgeryTokenAsync();
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", new SignInRequest(email, password));
        response.EnsureSuccessStatusCode();
        await client.UseFreshAntiforgeryTokenAsync();
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => Configure(builder, _postgres.GetConnectionString());

    private static void Configure(IWebHostBuilder builder, string connectionString)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    private sealed class RestartedApp(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => Configure(builder, connectionString);
    }
}

public static class ApiClientExtensions
{
    /// <summary>The token is tied to the signed-in User, so call this again after signing in or out.</summary>
    public static async Task UseFreshAntiforgeryTokenAsync(this HttpClient client)
    {
        var response = await client.GetFromJsonAsync<AntiforgeryTokenResponse>("/api/auth/antiforgery");
        client.DefaultRequestHeaders.Remove(ApiHeaders.Antiforgery);
        client.DefaultRequestHeaders.Add(ApiHeaders.Antiforgery, response!.Token);
    }
}
