using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Playwright;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.E2ETests.AppFixture))]

namespace TaskBoard.E2ETests;

/// <summary>
/// Starts the server on a real port with a new, seeded PostgreSQL, and one browser for all tests.
/// Two environment variables change that:
/// TASKBOARD_E2E_URL tests an application that is already running, such as the AppHost on http://localhost:5080.
/// TASKBOARD_E2E_CHROMIUM uses an installed Chromium instead of the one Playwright downloads.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _database;
    private WebApplicationFactory<Program>? _app;
    private IPlaywright? _playwright;

    public IBrowser Browser { get; private set; } = null!;

    public string BaseUrl { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        BaseUrl = Environment.GetEnvironmentVariable("TASKBOARD_E2E_URL") is { Length: > 0 } url
            ? url.TrimEnd('/')
            : await StartApplicationAsync();

        var chromium = Environment.GetEnvironmentVariable("TASKBOARD_E2E_CHROMIUM");
        if (string.IsNullOrEmpty(chromium) && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
        {
            throw new InvalidOperationException("Playwright could not install Chromium.");
        }

        _playwright = await Playwright.CreateAsync();
        Browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            ExecutablePath = string.IsNullOrEmpty(chromium) ? null : chromium,
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (Browser is not null)
        {
            await Browser.DisposeAsync();
        }

        _playwright?.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }

    private async Task<string> StartApplicationAsync()
    {
        _database = new PostgreSqlBuilder("postgres:18.6").Build();
        await _database.StartAsync();

        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseEnvironment("Development");
            host.UseSetting("ConnectionStrings:taskboard", _database.GetConnectionString());
        });
        // A real port, because a browser cannot reach the in-memory test server.
        _app.UseKestrel(0);
        _app.StartServer();
        return _app.ClientOptions.BaseAddress.ToString().TrimEnd('/');
    }
}
