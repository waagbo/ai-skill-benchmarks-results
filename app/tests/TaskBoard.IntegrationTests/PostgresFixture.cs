using Npgsql;
using TaskBoard.IntegrationTests;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>One PostgreSQL container for the whole run. Every test gets a database of its own in it.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync() => await container.StartAsync();

    /// <summary>A connection string for a database that does not exist yet. The application creates it.</summary>
    public string NewDatabase() =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = $"test_{Guid.NewGuid():N}" }
            .ConnectionString;

    public async ValueTask DisposeAsync() => await container.DisposeAsync();
}
