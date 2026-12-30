using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using TaskBoard.Shared.Contracts;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.IntegrationTests.PostgresFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>One PostgreSQL container for the whole run.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public ValueTask DisposeAsync() => _container.DisposeAsync();

    /// <summary>A connection string for a new, empty database.</summary>
    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}",
            // Every test has its own database; pools for all of them would use up the server's connections.
            Pooling = false,
        }
            .ConnectionString;
}

/// <summary>The real server on its own database, which it migrates and seeds as it starts.</summary>
public sealed class TestApp(string connectionString) : WebApplicationFactory<Program>
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";
    public const string Password = "Passw0rd!";

    public TestApp(PostgresFixture postgres)
        : this(postgres.NewDatabase())
    {
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }

    public async Task<HttpClient> SignInAsync(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
