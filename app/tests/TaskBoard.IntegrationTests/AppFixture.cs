using Aspire.Hosting;
using Aspire.Hosting.Testing;

using Npgsql;

// Tests share one application and database.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]
[assembly: AssemblyFixture(typeof(TaskBoard.IntegrationTests.AppFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>Starts the AppHost once for all tests, with a throwaway database and a random port.</summary>
public sealed class AppFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public Uri BaseAddress { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TaskBoard_AppHost>(
            ["Isolated=true"]);
        _app = await builder.BuildAsync();
        await _app.StartAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("web", timeout.Token);
        BaseAddress = _app.GetEndpoint("web", "http");
    }

    public async Task<NpgsqlConnection> OpenDatabaseAsync()
    {
        var connection = new NpgsqlConnection(await _app!.GetConnectionStringAsync("taskboard"));
        await connection.OpenAsync();
        return connection;
    }

    public static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async Task ExecuteAsync(string sql)
    {
        await using var connection = await OpenDatabaseAsync();
        await ExecuteAsync(connection, sql);
    }

    /// <summary>Waits until some query is queued behind a lock.</summary>
    public async Task WaitForBlockedQueryAsync()
    {
        await using var connection = await OpenDatabaseAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE wait_event_type = 'Lock'", connection);
        for (var attempt = 0; attempt < 200; attempt++)
        {
            if ((long)(await command.ExecuteScalarAsync())! > 0)
            {
                return;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException("No query was blocked.");
    }

    public Task UnlockAsync(string email) =>
        ExecuteAsync($"""UPDATE "AspNetUsers" SET "LockoutEnd" = NULL, "AccessFailedCount" = 0 WHERE "Email" = '{email}'""");

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
