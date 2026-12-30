using Microsoft.Playwright;
using TaskBoard.TestSupport;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E;

/// <summary>
/// A real server on a free port with a fresh seeded database, and a real browser per test.
/// The browser is Playwright's Chromium, or the one named in TASKBOARD_BROWSER.
/// </summary>
public abstract class BrowserTest(Postgres postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private IPlaywright _playwright = null!;
    private IBrowser _browser = null!;
    private readonly List<string> _pageErrors = [];

    protected IPage Page { get; private set; } = null!;
    protected string BaseUrl { get; private set; } = "";

    public async ValueTask InitializeAsync()
    {
        _app.UseKestrel(0);
        _app.StartServer();
        BaseUrl = _app.ClientOptions.BaseAddress.ToString().TrimEnd('/').Replace("127.0.0.1", "localhost");
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new()
        {
            ExecutablePath = Environment.GetEnvironmentVariable("TASKBOARD_BROWSER"),
        });
        Page = await NewPageAsync();
        SetDefaultExpectTimeout(15_000);
    }

    protected async Task<IPage> NewPageAsync()
    {
        var page = await _browser.NewPageAsync(new() { ViewportSize = new() { Width = 1440, Height = 800 } });
        // An unhandled error in the client, or anything the security policy blocked, fails the test.
        page.Console += (_, message) =>
        {
            if (message.Text.Contains("Unhandled exception") || message.Text.Contains("Content Security Policy"))
            {
                _pageErrors.Add(message.Text);
            }
        };
        page.PageError += (_, error) => _pageErrors.Add(error);
        return page;
    }

    public async ValueTask DisposeAsync()
    {
        await _browser.DisposeAsync();
        _playwright.Dispose();
        await _app.DisposeAsync();
        Assert.Empty(_pageErrors);
    }

    protected ILocator Id(string testId, IPage? page = null) => (page ?? Page).GetByTestId(testId);

    /// <summary>The native field of a Fluent input that carries the test id.</summary>
    protected ILocator Field(string testId, IPage? page = null) => Id(testId, page).Locator("input, textarea").First;

    protected ILocator List(string name, IPage? page = null) =>
        (page ?? Page).Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    protected ILocator Card(string title, IPage? page = null) =>
        (page ?? Page).Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    protected Task AssertCardsAsync(string list, params string[] titles) =>
        Expect(List(list).Locator(".card-title")).ToHaveTextAsync(titles);

    protected async Task SignInAsync(string name, IPage? page = null)
    {
        page ??= Page;
        await page.GotoAsync(BaseUrl + "/login");
        await Field("login-email", page).FillAsync($"{name}@example.test");
        await Field("login-password", page).FillAsync("Passw0rd!");
        await Id("login-submit", page).ClickAsync();
        await Expect(Id("logout", page)).ToBeVisibleAsync();
    }

    protected async Task OpenBoardAsync(string user = "alice", IPage? page = null)
    {
        await SignInAsync(user, page);
        await Id("board-tile", page).Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Card("Write the redirect map", page)).ToBeVisibleAsync();
    }

    protected async Task OpenCardAsync(string title, IPage? page = null)
    {
        await Card(title, page).ClickAsync();
        await Expect(Field("card-dialog-title", page)).ToHaveValueAsync(title);
    }

    protected async Task ChooseAsync(ILocator select, string option)
    {
        await select.ClickAsync();
        await select.Locator($"fluent-option:text-is(\"{option}\")").ClickAsync();
    }

    // Fluent UI sets roles through ElementInternals, which Playwright's role selectors do not see.
    protected ILocator Button(string name) =>
        Page.Locator($"fluent-button:text-is(\"{name}\"), fluent-button[aria-label=\"{name}\"]");

    protected ILocator Checkbox(string label) =>
        Page.Locator($"fluent-field:has(> label:text-is(\"{label}\")) > fluent-checkbox");
}
