using System.Diagnostics;
using Microsoft.Playwright;
using TaskBoard.E2E.Tests;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(AppFixture))]
// One application and one database serve all tests, so they run one after the other.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace TaskBoard.E2E.Tests;

/// <summary>
/// Starts the application the way a user does, with <c>dotnet run</c> on the AppHost, but on
/// an empty database that is thrown away afterwards.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    public const string Url = "http://localhost:5080";

    private readonly List<string> _output = [];
    private Process? _appHost;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        if (await IsUp())
        {
            throw new InvalidOperationException(
                $"Something already answers on {Url}. Stop it first: these tests start their own application.");
        }

        // A machine that cannot download Playwright's own build can name a Chromium or Chrome it has.
        var browser = Environment.GetEnvironmentVariable("TASKBOARD_E2E_BROWSER");
        if (string.IsNullOrEmpty(browser) && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
        {
            throw new InvalidOperationException(
                "Could not install Chromium for Playwright. Set TASKBOARD_E2E_BROWSER to the path of a Chrome or Chromium.");
        }

        StartAppHost();
        await WaitUntilUp(TimeSpan.FromMinutes(5));

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new() { ExecutablePath = string.IsNullOrEmpty(browser) ? null : browser });
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
        if (_appHost is { HasExited: false })
        {
            _appHost.Kill(entireProcessTree: true);
            await _appHost.WaitForExitAsync();

            // Aspire's orchestrator stops the server a moment later. Wait for that, so that a run
            // started right after this one finds the port free.
            var watch = Stopwatch.StartNew();
            while (await IsUp() && watch.Elapsed < TimeSpan.FromMinutes(1))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500));
            }
        }
    }

    private void StartAppHost()
    {
        var start = new ProcessStartInfo("dotnet", ["run", "--project", "src/TaskBoard.AppHost"])
        {
            WorkingDirectory = RepositoryRoot(),
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["TaskBoard__PersistData"] = "false";

        _appHost = Process.Start(start)!;
        _appHost.OutputDataReceived += Keep;
        _appHost.ErrorDataReceived += Keep;
        _appHost.BeginOutputReadLine();
        _appHost.BeginErrorReadLine();
    }

    private void Keep(object sender, DataReceivedEventArgs line)
    {
        lock (_output)
        {
            _output.Add(line.Data ?? "");
        }
    }

    private async Task WaitUntilUp(TimeSpan timeout)
    {
        var watch = Stopwatch.StartNew();
        while (watch.Elapsed < timeout && !_appHost!.HasExited)
        {
            if (await IsUp())
            {
                return;
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
        }

        lock (_output)
        {
            throw new InvalidOperationException(
                $"The application did not start. Is Docker running?\n{string.Join('\n', _output.TakeLast(40))}");
        }
    }

    private static async Task<bool> IsUp()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        try
        {
            using var response = await http.GetAsync(Url);
            return response.IsSuccessStatusCode;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "TaskBoard.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("TaskBoard.slnx not found above the test.");
    }
}
