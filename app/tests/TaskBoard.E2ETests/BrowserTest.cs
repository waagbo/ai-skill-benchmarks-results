using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2ETests;

/// <summary>A browser page of its own per test, and the words the tests are written in.</summary>
public abstract class BrowserTest(RunningApp app) : IAsyncLifetime
{
    private const string Password = "Passw0rd!";
    protected const string Alice = "alice@example.test";
    protected const string Carol = "carol@example.test";

    private readonly List<string> crashes = [];
    private IBrowserContext context = null!;
    protected IPage Page { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        context = await app.Browser.NewContextAsync(new()
        {
            BaseURL = app.Url,
            ViewportSize = new() { Width = 1440, Height = 700 },
            Locale = "en-GB",
        });
        context.SetDefaultTimeout(20_000);
        Page = await context.NewPageAsync();
        Page.PageError += (_, error) => crashes.Add(error);
        // Blazor reports an exception nobody handled as a "crit:" console message.
        Page.Console += (_, message) =>
        {
            if (message.Text.StartsWith("crit:", StringComparison.Ordinal))
            {
                crashes.Add(message.Text);
            }
        };
    }

    public async ValueTask DisposeAsync()
    {
        await context.DisposeAsync();
        Assert.Empty(crashes);
    }

    protected ILocator Id(string testId) => Page.GetByTestId(testId);

    /// <summary>The native input of a Fluent field, whether the attribute is on the component or the input.</summary>
    protected ILocator Input(string testId) => Page.Locator(
        $"[data-testid={testId}] input, [data-testid={testId}] textarea, input[data-testid={testId}]");

    protected ILocator List(string name) => Page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    protected ILocator Card(string title) => Page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    protected ILocator TitlesIn(string list) => List(list).Locator(".card-title");

    protected async Task SignInAsync(string email, string password = Password)
    {
        await Page.GotoAsync("login");
        await Input("login-email").FillAsync(email);
        await Input("login-password").FillAsync(password);
        await Id("login-submit").ClickAsync();
    }

    protected async Task OpenSeededBoardAsync(string email = Alice)
    {
        await SignInAsync(email);
        await Id("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync("Website relaunch");
    }

    /// <summary>Creates a board with these lists and cards through the UI, so a test can change it freely.</summary>
    protected async Task<string> NewBoardAsync(params (string List, string[] Cards)[] lists)
    {
        var name = $"Board {Guid.NewGuid():N}"[..14];
        await SignInAsync(Alice);
        await Id("board-create").ClickAsync();
        await Input("board-name-input").FillAsync(name);
        await Id("board-create-submit").ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync(name);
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
        await Id("list-add").ClickAsync();
        await Input("list-name-input").FillAsync(name);
        await Id("list-add-submit").ClickAsync();
        await Expect(List(name)).ToBeVisibleAsync();
    }

    protected async Task AddCardAsync(string list, string title)
    {
        await List(list).GetByTestId("card-add").ClickAsync();
        await Input("card-title-input").FillAsync(title);
        await Id("card-add-submit").ClickAsync();
        await Expect(Card(title)).ToBeVisibleAsync();
        await Expect(Id("card-add-submit")).ToHaveCountAsync(0);
    }

    /// <summary>Runs an action and waits until the server has answered the change it sends.</summary>
    protected Task SavingAsync(Func<Task> action) => Page.RunAndWaitForResponseAsync(
        action, response => response.Request.Method is "PUT" or "POST" or "DELETE" && response.Ok);

    protected async Task OpenCardAsync(string title)
    {
        await Card(title).ClickAsync();
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
        await Expect(Input("card-dialog-title")).ToHaveValueAsync(title);
    }

    protected async Task SaveCardAsync()
    {
        await Id("card-dialog-save").ClickAsync();
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
    }

    protected async Task PickListAsync(string list)
    {
        await Id("card-dialog-list").ClickAsync();
        await Id("card-dialog-list").Locator("fluent-option", new() { HasText = list }).ClickAsync();
    }

    protected static Regex Exactly(string text) => new($"^\\s*{Regex.Escape(text)}\\s*$");
}
