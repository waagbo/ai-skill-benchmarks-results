using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace TaskBoard.IntegrationTests;

/// <summary>One PostgreSQL container for a test run. Needs Docker.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6").Build();

    public Task InitializeAsync() => _container.StartAsync();

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>A database no other test has touched. The application creates and seeds it.</summary>
    public string NewConnectionString() => new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
    {
        Database = $"taskboard_{Guid.NewGuid():N}",
    }.ConnectionString;
}

/// <summary>The real application, in the Development environment, against the given database.</summary>
public sealed class TaskBoardApp(string connectionString) : WebApplicationFactory<Program>
{
    public string ConnectionString => connectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
    }
}
