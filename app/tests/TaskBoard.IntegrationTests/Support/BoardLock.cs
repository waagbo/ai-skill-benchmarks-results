using Npgsql;

namespace TaskBoard.IntegrationTests.Support;

/// <summary>A board's row locked from outside the server. Get one from <see cref="AppFixture.LockBoardAsync"/>.</summary>
public sealed class BoardLock : IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly NpgsqlConnection _holder;

    private BoardLock(string connectionString, NpgsqlConnection holder) =>
        (_connectionString, _holder) = (connectionString, holder);

    internal static async Task<BoardLock> TakeAsync(string connectionString, Guid boardId, CancellationToken cancel)
    {
        var holder = new NpgsqlConnection(connectionString);
        await holder.OpenAsync(cancel);
        await using var take = new NpgsqlCommand(
            """BEGIN; SELECT 1 FROM "Boards" WHERE "Id" = @id FOR UPDATE""", holder);
        take.Parameters.AddWithValue("id", boardId);
        await take.ExecuteNonQueryAsync(cancel);
        return new BoardLock(connectionString, holder);
    }

    /// <summary>Returns once this many requests are waiting for a lock. Fails after 20 seconds.</summary>
    public async Task WaitForQueuedAsync(int requests)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        await using var watcher = new NpgsqlConnection(_connectionString);
        await watcher.OpenAsync(timeout.Token);
        await using var count = new NpgsqlCommand(
            "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'",
            watcher);
        while ((long)(await count.ExecuteScalarAsync(timeout.Token))! < requests)
        {
            await Task.Delay(50, timeout.Token);
        }
    }

    /// <summary>Lets the queued requests through, in the order they arrived.</summary>
    public async Task ReleaseAsync()
    {
        await using var release = new NpgsqlCommand("ROLLBACK", _holder);
        await release.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }

    // Closing the connection gives up a lock that was not released.
    public ValueTask DisposeAsync() => _holder.DisposeAsync();
}
