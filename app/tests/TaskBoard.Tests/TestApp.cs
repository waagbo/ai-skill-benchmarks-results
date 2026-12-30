using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Tests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace TaskBoard.Tests;

/// <summary>One PostgreSQL container for the whole run; every test gets its own database in it.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public ValueTask InitializeAsync() => new(_container.StartAsync());

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    public string NewDatabase() => new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
    {
        Database = $"test_{Guid.NewGuid():N}",
    }.ConnectionString;
}

/// <summary>The real server, migrated and seeded as in development.</summary>
public sealed class TestApp(string connectionString) : WebApplicationFactory<Program>
{
    public string ConnectionString { get; } = connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", ConnectionString);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
    }

    public HttpClient CreateAnonymousClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            // The real address when the app listens on a port for browser tests.
            BaseAddress = ClientOptions.BaseAddress,
        });
        client.DefaultRequestHeaders.Add(ApiHeaders.Name, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string user)
    {
        var client = CreateAnonymousClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest($"{user}@example.test", "Passw0rd!"),
            TestContext.Current.CancellationToken);
        response.EnsureSuccessStatusCode();
        return client;
    }
}
