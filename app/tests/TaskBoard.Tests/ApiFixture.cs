using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

namespace TaskBoard.Tests;

/// <summary>
/// Starts one PostgreSQL container and one API host for the whole test collection.
/// The API migrates and seeds the empty database the same way it does in development.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _postgres;
    private WebApplicationFactory<Program>? _factory;

    public async Task InitializeAsync()
    {
        _postgres = new PostgreSqlBuilder("postgres:17")
            .WithDatabase("taskboard")
            .Build();

        await _postgres.StartAsync();

        // Program reads the connection string while the builder is created, so make it
        // available through the environment before the test host starts.
        Environment.SetEnvironmentVariable("ConnectionStrings__taskboard", _postgres.GetConnectionString());

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:taskboard"] = _postgres.GetConnectionString(),
                    });
                });
            });

        // Creating a client starts the host; the first request makes the server run
        // migrations and the development seed before it answers.
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    public async Task<HttpClient> CreateClientAsync(string email = "alice@example.test")
    {
        var client = _factory!.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passw0rd!"));
        response.EnsureSuccessStatusCode();

        var cookie = response.Headers.GetValues("Set-Cookie").First().Split(';', 2)[0];
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    public HttpClient CreateAnonymousClient() => _factory!.CreateClient();

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
