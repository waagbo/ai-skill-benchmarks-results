using System.Collections.Concurrent;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Playwright;
using TaskBoard.Data.Tests;

namespace TaskBoard.Client.Tests;

/// <summary>
/// The application in a browser: the real server on a new database of its own, seeded as for a developer, and
/// the client that it serves. A test fails if the client has an unhandled error.
/// </summary>
public abstract class BrowserTest(PostgresFixture postgres, BrowserFixture browser) : IAsyncLifetime
{
    protected const string Alice = "alice@example.test";
    protected const string Bob = "bob@example.test";
    protected const string Carol = "carol@example.test";
    protected const string Password = "Passw0rd!";

    private readonly List<IBrowserContext> _contexts = [];
    private readonly ConcurrentQueue<string> _errors = new();
    private WebApplicationFactory<Program> _app = null!;

    /// <summary>The address of the server, ending in a slash.</summary>
    protected Uri Address { get; private set; } = null!;

    /// <summary>The page of the first user. Not signed in at the start.</summary>
    protected IPage Page { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Assertions.SetDefaultExpectTimeout(20_000);

        _app = new ListeningServer(postgres.NewConnectionString());
        // A free port, as the tests run beside each other and beside a running application.
        _app.UseKestrel(0);
        _app.StartServer();
        Address = _app.ClientOptions.BaseAddress;

        Page = await NewPageAsync();
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var context in _contexts)
        {
            await context.DisposeAsync();
        }

        await _app.DisposeAsync();

        Assert.Empty(_errors);
    }

    /// <summary>A page in a browser of its own, so that another user can be signed in there.</summary>
    protected async Task<IPage> NewPageAsync()
    {
        var context = await browser.Browser.NewContextAsync(new()
        {
            BaseURL = Address.ToString(),
            ViewportSize = new() { Width = 1440, Height = 800 },
            Locale = "en-GB",
        });
        context.SetDefaultTimeout(20_000);
        _contexts.Add(context);

        var page = await context.NewPageAsync();
        page.PageError += (_, error) => _errors.Enqueue(error);
        page.Console += (_, message) =>
        {
            // Blazor writes its unhandled errors to the console. Refused requests are logged there too, and
            // those are part of some tests.
            if (message.Type == "error" && message.Text.Contains("Unhandled exception"))
            {
                _errors.Enqueue(message.Text);
            }
        };
        return page;
    }

    // The browser needs a server on a port, not the one in memory that the other tests use. A factory made
    // with WithWebHostBuilder does not pass UseKestrel on, hence the subclass.
    private sealed class ListeningServer(string connectionString) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder host) => host
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:taskboard", connectionString)
            .UseSetting("Logging:LogLevel:Default", "Warning");
    }

    protected static async Task SignInAsync(IPage page, string email = Alice)
    {
        await page.GotoAsync("login");
        await FillSignInAsync(page, email, Password);
        await Assertions.Expect(page.GetByTestId("board-create")).ToBeVisibleAsync();
    }

    protected static async Task FillSignInAsync(IPage page, string email, string password)
    {
        await Input(page, "login-email").FillAsync(email);
        await Input(page, "login-password").FillAsync(password);
        await page.GetByTestId("login-submit").ClickAsync();
    }

    /// <summary>Signs in and opens the seeded board.</summary>
    protected static async Task OpenSeededBoardAsync(IPage page, string email = Alice)
    {
        await SignInAsync(page, email);
        await page.GetByTestId("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Assertions.Expect(page.GetByTestId("card")).ToHaveCountAsync(8);
    }

    /// <summary>The native input in the Fluent UI component with this test ID.</summary>
    protected static ILocator Input(IPage page, string testId) => page.GetByTestId(testId).Locator("input");

    protected static ILocator Card(IPage page, string title) =>
        page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    protected static ILocator List(IPage page, string name) =>
        page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    /// <summary>A Fluent button, by its text.</summary>
    protected static ILocator Button(ILocator scope, string text) =>
        scope.Locator("fluent-button", new() { HasText = text });

    protected static Task ChooseFromMenuAsync(IPage page, string item) =>
        page.Locator("fluent-menu-item:visible", new() { HasText = item }).ClickAsync();

    /// <summary>Waits until the list shows exactly these cards, in this order.</summary>
    protected static Task ExpectCardsAsync(IPage page, string list, params string[] titles) =>
        Assertions.Expect(List(page, list).Locator(".card-title")).ToHaveTextAsync(titles);

    protected static async Task<ILocator> OpenCardAsync(IPage page, string title)
    {
        await Card(page, title).ClickAsync();
        var dialog = page.GetByTestId("card-dialog");
        await Assertions.Expect(dialog.GetByTestId("card-dialog-title")).ToBeVisibleAsync();
        // The dialog takes the focus when the card has arrived. Typing before that would be lost.
        await Assertions.Expect(dialog).ToBeFocusedAsync();
        return dialog;
    }
}
