using Microsoft.Playwright;

[assembly: AssemblyFixture(typeof(TaskBoard.Client.Tests.BrowserFixture))]

namespace TaskBoard.Client.Tests;

/// <summary>
/// One browser for the test run. It is the installed Google Chrome, or else the Chromium of Playwright, which
/// is downloaded the first time.
/// </summary>
public sealed class BrowserFixture : IAsyncLifetime
{
    private IPlaywright _playwright = null!;

    public IBrowser Browser { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        _playwright = await Playwright.CreateAsync();
        try
        {
            Browser = await _playwright.Chromium.LaunchAsync(new() { Channel = "chrome" });
        }
        catch (PlaywrightException)
        {
            if (Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
            {
                throw new InvalidOperationException(
                    "There is no Google Chrome, and Playwright could not download its Chromium.");
            }

            Browser = await _playwright.Chromium.LaunchAsync();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Browser.DisposeAsync();
        _playwright.Dispose();
    }
}
