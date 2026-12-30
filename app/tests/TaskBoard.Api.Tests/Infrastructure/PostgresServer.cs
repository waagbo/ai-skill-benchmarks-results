using Npgsql;
using TaskBoard.Api.Tests.Infrastructure;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>One disposable PostgreSQL container for the whole test run; each app gets its own database in it.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18.6")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public async ValueTask InitializeAsync() => await container.StartAsync();

    /// <summary>A database that does not exist yet. The server creates it when it applies the migrations.</summary>
    public string NewDatabaseConnectionString() =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():N}" }
            .ConnectionString;

    public async ValueTask DisposeAsync() => await container.DisposeAsync();
}
