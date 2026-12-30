using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Playwright;
using TaskBoard.E2ETests;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(RunningApp))]
// The tests share one application and one database, so they run one after another.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace TaskBoard.E2ETests;

/// <summary>
/// The application as <c>dotnet run</c> starts it: the AppHost, PostgreSQL in Docker and the web
/// project, but with an empty database that is seeded anew, on a free port. Plus one browser.
/// </summary>
public sealed class RunningApp : IAsyncLifetime
{
    private DistributedApplication? app;
    private IPlaywright? playwright;

    public IBrowser Browser { get; private set; } = null!;
    public string Url { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TaskBoard_AppHost>(
            ["--TaskBoard:EphemeralDatabase=true"], timeout.Token);
        app = await builder.BuildAsync(timeout.Token);
        await app.StartAsync(timeout.Token);
        await app.ResourceNotifications.WaitForResourceAsync("web", KnownResourceStates.Running, timeout.Token);
        Url = app.GetEndpoint("web", "http").ToString();
        await WaitForAnswerAsync(timeout.Token);

        playwright = await Playwright.CreateAsync();
        // Set to use a Chromium that is already on the machine instead of the one Playwright downloads.
        var executable = Environment.GetEnvironmentVariable("TASKBOARD_CHROMIUM");
        if (executable is null && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
        {
            throw new InvalidOperationException("Playwright could not install Chromium.");
        }

        Browser = await playwright.Chromium.LaunchAsync(new() { ExecutablePath = executable });
    }

    // The web project answers only once its database is migrated and seeded.
    private async Task WaitForAnswerAsync(CancellationToken cancellation)
    {
        using var http = new HttpClient();
        while (true)
        {
            try
            {
                using var response = await http.GetAsync(Url, cancellation);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (HttpRequestException)
            {
                // Not listening yet.
            }

            await Task.Delay(500, cancellation);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        playwright?.Dispose();
        if (app is not null)
        {
            await app.DisposeAsync();
        }
    }
}
