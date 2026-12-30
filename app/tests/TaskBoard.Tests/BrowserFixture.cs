using Microsoft.Playwright;
using TaskBoard.Tests;

[assembly: AssemblyFixture(typeof(BrowserFixture))]

namespace TaskBoard.Tests;

/// <summary>
/// One browser for the whole run. Set TASKBOARD_TEST_BROWSER to "chrome" or "msedge" to use an installed
/// browser instead of Playwright's own Chromium.
/// </summary>
public sealed class BrowserFixture : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public IBrowser Browser => _browser!;

    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new()
        {
            Channel = Environment.GetEnvironmentVariable("TASKBOARD_TEST_BROWSER"),
        });
    }

    public async ValueTask DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }
}
