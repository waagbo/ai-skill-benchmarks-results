using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

/// <summary>
/// One browser session per test. Elements are found by the data-testid values of TASK.md where it names one.
/// Fluent UI web components give their roles to the browser in a way Playwright does not see,
/// so some are found by element name and text.
/// </summary>
public abstract partial class BrowserTest(AppFixture app) : IAsyncLifetime
{
    private IBrowserContext _context = null!;
    private readonly List<string> _errors = [];

    protected IPage Page { get; private set; } = null!;

    protected AppFixture App => app;

    /// <summary>A test class for another kind of device changes this.</summary>
    protected virtual bool HasTouch => false;

    public async ValueTask InitializeAsync()
    {
        _context = await app.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = app.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1440, Height = 800 },
            HasTouch = HasTouch,
        });
        Page = await _context.NewPageAsync();
        Page.SetDefaultTimeout(15_000);
        Page.PageError += (_, error) => _errors.Add(error);
        Page.Console += (_, message) =>
        {
            // The browser also logs refused requests, which some tests cause on purpose.
            if (message.Type == "error" && !message.Text.StartsWith("Failed to load resource", StringComparison.Ordinal))
            {
                _errors.Add(message.Text);
            }
        };
    }

    public async ValueTask DisposeAsync()
    {
        if (TestContext.Current.TestState?.Result == TestResult.Failed)
        {
            var path = Path.Combine(AppContext.BaseDirectory, $"failure-{Guid.NewGuid():N}.png");
            await Page.ScreenshotAsync(new PageScreenshotOptions { Path = path });
            TestContext.Current.TestOutputHelper?.WriteLine($"Screenshot: {path}");
        }

        await _context.DisposeAsync();
        // Script errors and Content Security Policy violations fail the test.
        Assert.Empty(_errors);
    }

    protected ILocator ById(string testId) => Page.GetByTestId(testId);

    /// <summary>The native input or textarea inside a Fluent UI field.</summary>
    protected ILocator Field(string testId) => ById(testId).Locator("input, textarea");

    protected ILocator TextBox(string name) => Page.GetByRole(AriaRole.Textbox, new() { Name = name });

    protected ILocator Button(string text) => Page.Locator("fluent-button").Filter(new() { HasTextRegex = Exactly(text) });

    protected ILocator IconButton(string title) => Page.Locator($"fluent-button[title=\"{title}\"]");

    protected ILocator MenuItem(string text) => Page.GetByRole(AriaRole.Menuitem, new() { Name = text, Exact = true });

    protected ILocator List(string name) => Page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    protected ILocator Card(string title) => Page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    protected async Task<string> CardsInAsync(string list)
    {
        var titles = await List(list).GetByTestId("card").EvaluateAllAsync<string[]>("cards => cards.map(c => c.dataset.cardTitle)");
        return string.Join(", ", titles);
    }

    protected Task ExpectCardsAsync(string list, params string[] titles) => Expect.EventuallyAsync(string.Join(", ", titles), () => CardsInAsync(list));

    protected async Task SignInAsync(string user = "alice")
    {
        await Page.GotoAsync("/");
        await Field("login-email").FillAsync($"{user}@example.test");
        await Field("login-password").FillAsync("Passw0rd!");
        await ById("login-submit").ClickAsync();
        await ById("logout").WaitForAsync();
    }

    /// <summary>Signs in and makes a new board with the given lists and cards, so tests do not share data.</summary>
    protected async Task<string> NewBoardAsync(params (string List, string[] Cards)[] lists)
    {
        await SignInAsync();
        var name = $"Board {Guid.NewGuid():N}";
        await ById("board-create").ClickAsync();
        await Field("board-name-input").FillAsync(name);
        await ById("board-create-submit").ClickAsync();
        await ById("board-tile").Filter(new() { HasText = name }).ClickAsync();
        await Assertions.Expect(ById("board-title")).ToHaveTextAsync(name);

        foreach (var (list, cards) in lists)
        {
            await AddListAsync(list);
            foreach (var card in cards)
            {
                await AddCardAsync(list, card);
            }
        }

        return name;
    }

    protected async Task AddListAsync(string name)
    {
        await ById("list-add").ClickAsync();
        await Field("list-name-input").FillAsync(name);
        await ById("list-add-submit").ClickAsync();
        await List(name).WaitForAsync();
    }

    protected async Task AddCardAsync(string list, string title)
    {
        await List(list).GetByTestId("card-add").ClickAsync();
        await List(list).GetByTestId("card-title-input").Locator("input").FillAsync(title);
        await List(list).GetByTestId("card-add-submit").ClickAsync();
        await List(list).Locator($"[data-card-title=\"{title}\"]").WaitForAsync();
    }

    protected async Task OpenCardAsync(string title)
    {
        await Card(title).ClickAsync();
        await ById("card-dialog").WaitForAsync();
    }

    protected async Task SaveCardAsync()
    {
        await ById("card-dialog-save").ClickAsync();
        await Assertions.Expect(ById("card-dialog")).ToHaveCountAsync(0);
    }

    private static Regex Exactly(string text) => new($"^\\s*{Regex.Escape(text)}\\s*$");
}

/// <summary>Waits until a value that Playwright has no assertion for becomes what is expected.</summary>
public static class Expect
{
    public static async Task EventuallyAsync(string expected, Func<Task<string>> actual)
    {
        var deadline = DateTime.UtcNow.AddSeconds(10);
        var value = await actual();
        while (value != expected && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
            value = await actual();
        }

        Assert.Equal(expected, value);
    }
}
