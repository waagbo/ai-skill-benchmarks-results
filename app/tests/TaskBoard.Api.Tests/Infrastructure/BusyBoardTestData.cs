using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Requests that overlap another change to their Board, in a set order.</summary>
public static class BusyBoardTestData
{
    /// <summary>
    /// Holds the Board's lock, as a change under way would, and sends the requests one after another, each once the
    /// one before is waiting for that lock. Then does <paramref name="meanwhile"/> in the same transaction and lets
    /// them go, the first sent first.
    /// </summary>
    public static async Task<HttpResponseMessage[]> SendWhileBusyAsync(
        this TaskBoardApp app, Guid boardId, Func<AppDbContext, Task> meanwhile,
        params IEnumerable<Func<Task<HttpResponseMessage>>> requests)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.LockBoardAsync(boardId);

        var sent = new List<Task<HttpResponseMessage>>();
        foreach (var request in requests)
        {
            sent.Add(request());
            await UntilWaitingAsync(app, sent);
        }

        await meanwhile(db);
        await transaction.CommitAsync();
        return await Task.WhenAll(sent);
    }

    // One that is answered without waiting is let pass, for the test to find in its answer.
    private static async Task UntilWaitingAsync(TaskBoardApp app, List<Task<HttpResponseMessage>> sent)
    {
        // Its own connection: what one transaction sees of the others' activity stands still.
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var since = Stopwatch.StartNew();
        while (await db.Database.SqlQuery<int>(
            $"""
            SELECT count(*)::int AS "Value" FROM pg_stat_activity
            WHERE datname = current_database() AND wait_event_type = 'Lock'
            """).SingleAsync() < sent.Count(request => !request.IsCompleted))
        {
            Assert.True(since.Elapsed < TimeSpan.FromSeconds(10), "A request neither waited nor was answered.");
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
    }
}
