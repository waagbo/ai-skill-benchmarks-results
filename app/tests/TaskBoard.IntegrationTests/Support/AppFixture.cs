using System.Net;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace TaskBoard.IntegrationTests.Support;

/// <summary>
/// The whole application, started through the AppHost with a throwaway database that holds the seed data.
/// Use it as <c>IClassFixture&lt;AppFixture&gt;</c>: each test class gets its own application and database,
/// so classes never see each other's changes.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    // Every AppHost builds the server as it starts, and builds running side by side break each other,
    // so applications start one at a time. The tests themselves still run in parallel.
    private static readonly SemaphoreSlim BuildLock = new(1, 1);

    private DistributedApplication? _app;

    public Uri BaseAddress { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        await BuildLock.WaitAsync(timeout.Token);
        try
        {
            var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TaskBoard_AppHost>(
                ["UseDataVolume=false"], timeout.Token);
            // The AppHost starts building the server from here on, not only from StartAsync.
            _app = await builder.BuildAsync(timeout.Token);
            await _app.StartAsync(timeout.Token);
            await _app.Services.GetRequiredService<ResourceNotificationService>()
                .WaitForResourceHealthyAsync("server", timeout.Token);
        }
        finally
        {
            BuildLock.Release();
        }

        BaseAddress = _app.GetEndpoint("server", "http");
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }

    /// <summary>
    /// Holds the lock that the server takes on a board before changing it, so that a test can queue requests
    /// behind it and decide what happens in between.
    /// </summary>
    public async Task<BoardLock> LockBoardAsync(Guid boardId)
    {
        var cancel = TestContext.Current.CancellationToken;
        return await BoardLock.TakeAsync((await _app!.GetConnectionStringAsync("taskboard", cancel))!, boardId, cancel);
    }

    /// <summary>A browser-like client with its own cookies, not signed in. Redirects are not followed.</summary>
    public Browser NewBrowser() => new(BaseAddress);
}
