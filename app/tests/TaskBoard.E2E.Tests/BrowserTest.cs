using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E.Tests;

/// <summary>A test with a browser of its own, and the steps the tests share.</summary>
public abstract class BrowserTest(AppFixture app) : IAsyncLifetime
{
    private readonly List<IBrowserContext> _contexts = [];
    private readonly List<string> _pageErrors = [];

    protected IPage Page { get; private set; } = null!;

    public async ValueTask InitializeAsync() => Page = await NewBrowser();

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }

        // A rendering error leaves the page dead but quiet, so look for it after every test.
        Assert.Empty(_pageErrors);
    }

    /// <summary>A browser with its own cookies, for a second user.</summary>
    protected async Task<IPage> NewBrowser()
    {
        var context = await app.Browser.NewContextAsync(new()
        {
            BaseURL = AppFixture.Url,
            Locale = "en-GB",
            ViewportSize = new() { Width = 1440, Height = 800 },
        });
        _contexts.Add(context);
        context.SetDefaultTimeout(20_000);
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => _pageErrors.Add(error);
        page.Console += (_, message) =>
        {
            if (message.Text.Contains("Unhandled exception rendering component", StringComparison.Ordinal))
            {
                _pageErrors.Add(message.Text);
            }
        };
        return page;
    }

    /// <summary>The native input inside a Fluent input.</summary>
    protected static ILocator Input(IPage page, string testId) => page.Locator($"[data-testid={testId}] input");

    protected ILocator Input(string testId) => Input(Page, testId);

    protected ILocator List(string name) => Page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    protected ILocator Card(string title) => Page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    protected ILocator Dialog => Page.GetByTestId("card-dialog");

    /// <summary>A Fluent button by its text. Fluent buttons carry their role where a role query cannot see it.</summary>
    protected ILocator Button(string text) => Page.Locator("fluent-button:visible", new() { HasTextString = text });

    /// <summary>An icon button by the name a screen reader reads out.</summary>
    protected ILocator IconButton(string label) => Page.Locator($"fluent-button[aria-label=\"{label}\"]");

    protected ILocator MenuItem(string text) => Page.Locator("fluent-menu-item:visible", new() { HasTextString = text });

    protected static async Task SignIn(IPage page, string name)
    {
        await page.GotoAsync("/login");
        await Input(page, "login-email").FillAsync($"{name}@example.test");
        await Input(page, "login-password").FillAsync("Passw0rd!");
        await page.GetByTestId("login-submit").ClickAsync();
        await Expect(page.GetByTestId("logout")).ToBeVisibleAsync();
    }

    protected Task SignIn(string name = "alice") => SignIn(Page, name);

    /// <summary>Signs in as Alice and opens a new board with these lists.</summary>
    protected async Task<string> NewBoard(params string[] lists)
    {
        var name = $"Board {Guid.NewGuid().ToString("N")[..8]}";
        await SignIn();
        await Page.GetByTestId("board-create").ClickAsync();
        await Input("board-name-input").FillAsync(name);
        await Page.GetByTestId("board-create-submit").ClickAsync();
        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync(name);
        foreach (var list in lists)
        {
            await AddList(list);
        }

        return name;
    }

    protected async Task AddList(string name)
    {
        await Page.GetByTestId("list-add").ClickAsync();
        await Input("list-name-input").FillAsync(name);
        await Page.GetByTestId("list-add-submit").ClickAsync();
        await Expect(List(name)).ToBeVisibleAsync();
    }

    protected async Task AddCards(string list, params string[] titles)
    {
        foreach (var title in titles)
        {
            await List(list).GetByTestId("card-add").ClickAsync();
            await List(list).Locator("[data-testid=card-title-input] input").FillAsync(title);
            await List(list).GetByTestId("card-add-submit").ClickAsync();
            await Expect(Card(title)).ToBeVisibleAsync();
        }
    }

    protected async Task OpenCard(string title)
    {
        await Card(title).ClickAsync();
        await Expect(Dialog).ToBeVisibleAsync();
    }

    protected async Task SaveCard()
    {
        await Page.GetByTestId("card-dialog-save").ClickAsync();
        await Expect(Dialog).ToHaveCountAsync(0);
    }

    protected async Task ExpectCards(string list, params string[] titles)
    {
        var cards = List(list).GetByTestId("card");
        await Expect(cards).ToHaveCountAsync(titles.Length);
        for (var i = 0; i < titles.Length; i++)
        {
            await Expect(cards.Nth(i)).ToHaveAttributeAsync("data-card-title", titles[i]);
        }
    }

    protected async Task ExpectLists(params string[] names)
    {
        var lists = Page.GetByTestId("list");
        await Expect(lists).ToHaveCountAsync(names.Length);
        for (var i = 0; i < names.Length; i++)
        {
            await Expect(lists.Nth(i)).ToHaveAttributeAsync("data-list-name", names[i]);
        }
    }
}
