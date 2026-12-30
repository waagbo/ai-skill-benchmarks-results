using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using TaskBoard.IntegrationTests;
using TaskBoard.Shared;
using TaskBoard.Web.Data;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace TaskBoard.IntegrationTests;

/// <summary>One PostgreSQL container for the whole run. Each app gets its own database in it.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    // Every test database gets its own connection pool, which soon passes PostgreSQL's default of 100.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6")
        .WithCommand("-c", "max_connections=1000")
        .Build();

    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}",
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>The real application, started against <paramref name="connectionString"/>.</summary>
public sealed class AppFactory(
    string connectionString, string environment = "Development", TimeProvider? clock = null,
    Action<IServiceCollection>? configure = null)
    : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
        if (clock is not null)
            builder.ConfigureServices(services => services.AddSingleton(clock));
        if (configure is not null)
            builder.ConfigureServices(configure);
    }

    /// <summary>Runs <paramref name="work"/> against the database of the running application.</summary>
    internal async Task<T> QueryAsync<T>(Func<BoardDbContext, Task<T>> work)
    {
        await using var scope = Services.CreateAsyncScope();
        return await work(scope.ServiceProvider.GetRequiredService<BoardDbContext>());
    }
}

public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public static class SignIn
{
    /// <summary>A client with the session cookie of a seeded user.</summary>
    public static async Task<HttpClient> SignInAsync(this AppFactory app, string email)
    {
        var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
