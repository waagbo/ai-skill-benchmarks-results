using System.Text.RegularExpressions;

namespace TaskBoard.E2E;

/// <summary>
/// A browser against the running application. Start it first with
/// <c>dotnet run --project src/TaskBoard.AppHost</c>.
/// </summary>
public sealed class Browser : IAsyncLifetime
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public static string BaseUrl => Environment.GetEnvironmentVariable("TASKBOARD_URL") ?? "http://localhost:5080";

    public async Task InitializeAsync()
    {
        // PLAYWRIGHT_CHANNEL=chrome uses an installed Chrome instead of downloading Chromium.
        var channel = Environment.GetEnvironmentVariable("PLAYWRIGHT_CHANNEL");
        if (channel is null && Microsoft.Playwright.Program.Main(["install", "chromium"]) != 0)
        {
            throw new InvalidOperationException("Could not install the browser for the tests.");
        }

        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new() { Channel = channel });
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();
    }

    public async Task<IPage> VisitorAsync()
    {
        var context = await _browser!.NewContextAsync(new()
        {
            BaseURL = BaseUrl,
            ViewportSize = new() { Width = 1440, Height = 900 },
        });
        context.SetDefaultTimeout(20_000);
        return await context.NewPageAsync();
    }

    public async Task<IPage> SignedInAsync(string email)
    {
        var page = await VisitorAsync();
        await page.GotoAsync("/");
        await page.SignInAsync(email);
        await Expect(page.GetByTestId("logout")).ToBeVisibleAsync();
        return page;
    }
}

[CollectionDefinition(Name)]
public sealed class BrowserCollection : ICollectionFixture<Browser>
{
    public const string Name = "browser";
}

/// <summary>What a user can do, expressed with the test ids of TASK.md.</summary>
public static class AppPage
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    public static async Task SignInAsync(this IPage page, string email, string password = "Passw0rd!")
    {
        await page.GetByTestId("login-email").Locator("input").FillAsync(email);
        await page.GetByTestId("login-password").Locator("input").FillAsync(password);
        await page.GetByTestId("login-submit").ClickAsync();
    }

    /// <summary>Creates a board of its own, so a test never changes the seeded data.</summary>
    public static async Task<string> CreateBoardAsync(this IPage page)
    {
        // The angle brackets check that a name is never taken for HTML.
        var name = $"E2E <{Guid.NewGuid().ToString("N")[..8]}> & co";
        await page.GetByTestId("board-create").ClickAsync();
        await page.GetByTestId("board-name-input").Locator("input").FillAsync(name);
        await page.GetByTestId("board-create-submit").ClickAsync();
        await Expect(page.GetByTestId("board-title")).ToHaveTextAsync(name);
        return name;
    }

    public static async Task DeleteBoardAsync(this IPage page)
    {
        await page.Locator("[aria-label=\"Board actions\"]").ClickAsync();
        await page.GetByRole(AriaRole.Menuitem, new() { Name = "Delete board" }).ClickAsync();
        await page.Button("Delete").ClickAsync();
        await Expect(page.GetByTestId("board-create")).ToBeVisibleAsync();
    }

    // Fluent buttons take their role from the web component's internals, which Playwright's role
    // selectors cannot see, so they are found by element and text.
    public static ILocator Button(this IPage page, string text) =>
        page.Locator("fluent-button").Filter(new() { HasTextRegex = Exactly(text) });

    public static ILocator Button(this ILocator scope, string text) =>
        scope.Locator("fluent-button").Filter(new() { HasTextRegex = Exactly(text) });

    private static Regex Exactly(string text) => new($@"^\s*{Regex.Escape(text)}\s*$");

    public static ILocator List(this IPage page, string name) =>
        page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    public static ILocator Card(this IPage page, string title) =>
        page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    public static async Task AddListAsync(this IPage page, string name)
    {
        await page.GetByTestId("list-add").ClickAsync();
        await page.GetByTestId("list-name-input").Locator("input").FillAsync(name);
        await page.GetByTestId("list-add-submit").ClickAsync();
        await Expect(page.List(name)).ToBeVisibleAsync();
    }

    public static async Task AddCardAsync(this IPage page, string list, string title)
    {
        var column = page.List(list);
        await column.GetByTestId("card-add").ClickAsync();
        await column.GetByTestId("card-title-input").Locator("input").FillAsync(title);
        await column.GetByTestId("card-add-submit").ClickAsync();
        await Expect(column.Locator($"[data-card-title=\"{title}\"]")).ToBeVisibleAsync();
    }

    public static async Task<ILocator> OpenCardAsync(this IPage page, string title)
    {
        await page.Card(title).ClickAsync();
        var dialog = page.GetByTestId("card-dialog");
        await Expect(dialog.GetByTestId("card-dialog-title").Locator("input")).ToHaveValueAsync(title);
        return dialog;
    }

    public static async Task SaveCardAsync(this IPage page)
    {
        await page.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(page.GetByTestId("card-dialog")).ToHaveCountAsync(0);
    }

    /// <summary>The titles in each list, in order, once the page shows them.</summary>
    public static async Task ExpectCardsAsync(this IPage page, string list, params string[] titles)
    {
        var cards = page.List(list).GetByTestId("card");
        await Expect(cards).ToHaveCountAsync(titles.Length);
        for (var i = 0; i < titles.Length; i++)
        {
            await Expect(cards.Nth(i)).ToHaveAttributeAsync("data-card-title", titles[i]);
        }
    }
}
