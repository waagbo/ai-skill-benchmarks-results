using Npgsql;
using Testcontainers.PostgreSql;

namespace TaskBoard.Api.Tests.Support;

/// <summary>One PostgreSQL container for the whole test run; each caller gets its own empty database.</summary>
internal static class PostgresServer
{
    private static readonly Lazy<Task<PostgreSqlContainer>> Container = new(async () =>
    {
        var container = new PostgreSqlBuilder("postgres:18.6").Build();
        await container.StartAsync();
        return container; // Testcontainers' reaper removes it when the test process ends.
    });

    public static async Task<string> NewDatabaseAsync()
    {
        var container = await Container.Value;
        var connectionString = new NpgsqlConnectionStringBuilder(container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}",
        };
        return connectionString.ConnectionString; // Created by the application's migrations.
    }
}
