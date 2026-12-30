using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Data.Seeding;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Data.Tests.PostgresFixture))]

namespace TaskBoard.Data.Tests;

/// <summary>One PostgreSQL container for the test run. Each test gets a database of its own in it.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    /// <summary>The day the test databases are seeded on.</summary>
    public static readonly DateOnly Today = new(2026, 3, 10);

    // The version that Aspire.Hosting.PostgreSQL starts.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    /// <summary>The connection string of a database that does not exist yet.</summary>
    public string NewConnectionString() =>
        new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = $"test_{Guid.NewGuid():N}",
        }.ConnectionString;

    public static TaskBoardDbContext Connect(string connectionString) =>
        new(new DbContextOptionsBuilder<TaskBoardDbContext>().UseNpgsql(connectionString).Options);

    /// <summary>A migrated and seeded database.</summary>
    public async Task<string> CreateSeededDatabaseAsync()
    {
        var connectionString = NewConnectionString();
        await using var db = Connect(connectionString);
        await db.Database.MigrateAsync();
        await DevelopmentSeed.SeedAsync(db, Today);
        return connectionString;
    }
}
