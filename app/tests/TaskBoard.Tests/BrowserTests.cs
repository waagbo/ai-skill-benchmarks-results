using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Tests;

/// <summary>
/// The application as a user meets it: the server on a real port, the Blazor client in a browser.
/// Elements are found by the data-testid attributes listed in TASK.md wherever it lists one.
/// </summary>
public sealed class BrowserTests(PostgresServer postgres, BrowserFixture browser) : IAsyncLifetime
{
    private TestApp _app = null!;
    private IBrowserContext _context = null!;
    private IPage _page = null!;
    private readonly List<string> _errors = [];

    public async ValueTask InitializeAsync()
    {
        _app = new TestApp(postgres.NewDatabase());
        _app.UseKestrel(0);
        _app.StartServer();

        _context = await browser.Browser.NewContextAsync(new()
        {
            BaseURL = _app.ClientOptions.BaseAddress.ToString(),
            ViewportSize = new() { Width = 1440, Height = 800 },
        });
        _context.SetDefaultTimeout(30_000);
        _page = await _context.NewPageAsync();
        _page.PageError += (_, message) => _errors.Add(message);
        _page.Console += (_, message) =>
        {
            // The browser logs the 401 that tells the client nobody is signed in yet.
            if (message.Type == "error" && !message.Text.Contains("401"))
            {
                _errors.Add(message.Text);
            }
        };
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task The_elements_of_the_verification_contract_work()
    {
        await SignInAsync("alice");
        await Expect(Id("board-tile")).ToContainTextAsync(["Website relaunch"]);

        await Id("board-create").ClickAsync();
        await Input("board-name-input").FillAsync("Launch party");
        await Id("board-create-submit").ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync("Launch party");

        foreach (var name in new[] { "To do", "Done" })
        {
            await Id("list-add").ClickAsync();
            await Input("list-name-input").FillAsync(name);
            await Id("list-add-submit").ClickAsync();
            await Expect(ListNamed(name)).ToBeVisibleAsync();
        }

        await ListNamed("To do").GetByTestId("card-add").ClickAsync();
        await ListNamed("To do").GetByTestId("card-title-input").Locator("input").FillAsync("Book the room");
        await ListNamed("To do").GetByTestId("card-add-submit").ClickAsync();
        await ExpectCardsAsync("To do", "Book the room");

        await CardNamed("Book the room").ClickAsync();
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
        await Input("card-dialog-title").FillAsync("Book the big room");
        await Id("card-dialog-description").Locator("textarea").FillAsync("Forty people");
        await ChooseListAsync("Done");
        await Id("card-dialog-save").ClickAsync();
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await ExpectCardsAsync("Done", "Book the big room");

        await _page.ReloadAsync();
        await ExpectCardsAsync("Done", "Book the big room");
        await CardNamed("Book the big room").ClickAsync();
        await Expect(Id("card-dialog-description").Locator("textarea")).ToHaveValueAsync("Forty people");
        await Id("card-dialog-remove").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(0);

        await _page.Locator("fluent-link.brand").ClickAsync();
        await Expect(Id("board-tile")).ToContainTextAsync(["Website relaunch", "Launch party"]);

        await Id("logout").ClickAsync();
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Cards_can_be_dragged_within_and_between_lists()
    {
        await OpenSeededBoardAsync();

        // Down within a list: the card takes the place of the one it is dropped on.
        await DragAsync("Write the redirect map", CardNamed("Collect customer quotes"));
        await ExpectCardsAsync("Backlog", "Choose an analytics tool", "Collect customer quotes", "Write the redirect map");

        // Up within a list.
        await DragAsync("Write the redirect map", CardNamed("Choose an analytics tool"));
        await ExpectCardsAsync("Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");

        // Onto a card in another list, and into a list's empty space.
        await DragAsync("Write the redirect map", CardNamed("Design the pricing page"));
        await ExpectCardsAsync("In progress", "Write the redirect map", "Design the pricing page", "Move the blog to the new CMS");
        await DragAsync("Design the pricing page", ListNamed("Done").GetByTestId("card-add"));
        await ExpectCardsAsync("Done", "Set up the staging environment", "Design the pricing page");

        await _page.ReloadAsync();
        await ExpectCardsAsync("Backlog", "Choose an analytics tool", "Collect customer quotes");
        await ExpectCardsAsync("In progress", "Write the redirect map", "Move the blog to the new CMS");
        await ExpectCardsAsync("Done", "Set up the staging environment", "Design the pricing page");
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Cards_can_be_moved_with_the_keyboard()
    {
        await OpenSeededBoardAsync();
        var card = CardNamed("Write the redirect map");
        await card.FocusAsync();

        await PressAndSaveAsync("Alt+ArrowDown");
        await ExpectCardsAsync("Backlog", "Choose an analytics tool", "Write the redirect map", "Collect customer quotes");
        await Expect(card).ToBeFocusedAsync();

        await PressAndSaveAsync("Alt+ArrowRight");
        await ExpectCardsAsync("In progress", "Design the pricing page", "Write the redirect map", "Move the blog to the new CMS");
        await Expect(card).ToBeFocusedAsync();
        await Expect(_page.Locator("[aria-live]").Filter(new() { HasText = "Moved" }))
            .ToHaveTextAsync("Moved Write the redirect map to In progress, position 2 of 3.");

        await PressAndSaveAsync("Alt+ArrowUp");
        await PressAndSaveAsync("Alt+ArrowLeft");
        await ExpectCardsAsync("Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");

        await Expect(card).ToBeFocusedAsync();
        await _page.Keyboard.PressAsync("Enter");
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
        await _page.Keyboard.PressAsync("Escape");
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await Expect(card).ToBeFocusedAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task The_board_can_be_filtered_by_text_and_label()
    {
        await OpenSeededBoardAsync();

        await Input("filter-text").FillAsync("PRIC");
        await Expect(Id("card")).ToHaveCountAsync(1);

        await Input("filter-text").FillAsync("");
        await LabelFilter("Design").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(2);

        await LabelFilter("Marketing").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(3);

        await Input("filter-text").FillAsync("audit");
        await Expect(Id("card")).ToHaveCountAsync(1);

        await Input("filter-text").FillAsync("");
        await LabelFilter("Design").ClickAsync();
        await LabelFilter("Marketing").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(8);
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task The_card_dialog_edits_checklist_labels_assignees_and_due_date()
    {
        await OpenSeededBoardAsync();
        await CardNamed("Write the redirect map").ClickAsync();
        var dialog = Id("card-dialog");

        await dialog.Locator("input[type=date]").FillAsync("2000-03-09");

        await Button(dialog, "Add an item").ClickAsync();
        var newItem = dialog.GetByLabel("New item").Locator("input");
        await newItem.FillAsync("Crawl the old site");
        await newItem.PressAsync("Enter");
        await Expect(dialog.Locator(".checklist-item")).ToHaveCountAsync(1);
        await dialog.Locator(".checklist-item fluent-checkbox").ClickAsync();
        await newItem.FillAsync("Typed but never added");

        await Button(dialog, "Add a label").ClickAsync();
        await dialog.Locator(".picker fluent-checkbox[aria-label=Research]").ClickAsync();
        await dialog.Locator(".new-label input").First.FillAsync("Urgent");
        await Button(dialog, "Create label").ClickAsync();
        await Expect(dialog.Locator(".chosen-labels")).ToContainTextAsync("Urgent");

        await Button(dialog, "Assign a member").ClickAsync();
        await dialog.Locator(".picker fluent-field").Filter(new() { HasText = "Bob Lind" }).Locator("fluent-checkbox").ClickAsync();

        await Id("card-dialog-save").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await _page.ReloadAsync();

        var card = CardNamed("Write the redirect map");
        await Expect(card.Locator(".due.overdue")).ToContainTextAsync("9 Mar 2000 overdue");
        await Expect(card.Locator(".checklist-progress")).ToContainTextAsync("1 of 2");
        await Expect(card.Locator(".label")).ToHaveTextAsync(["Content", "Research", "Urgent"]);
        await Expect(card.Locator("fluent-avatar")).ToHaveAttributeAsync("aria-label", "Bob Lind");

        // Cancel throws the edits away.
        await card.ClickAsync();
        await Input("card-dialog-title").FillAsync("Never saved");
        await Button(dialog, "Cancel").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(card).ToBeVisibleAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Lists_can_be_renamed_and_reordered_again_and_again()
    {
        await OpenSeededBoardAsync();
        var names = _page.Locator("[data-testid=list] h2");

        await ChooseFromListMenuAsync("Review", "Move left");
        await Expect(names).ToHaveTextAsync(["Backlog", "Review", "In progress", "Done"]);

        // The menu of a list that has been moved has to keep working.
        await ChooseFromListMenuAsync("Review", "Move left");
        await Expect(names).ToHaveTextAsync(["Review", "Backlog", "In progress", "Done"]);
        await ChooseFromListMenuAsync("Backlog", "Move right");
        await Expect(names).ToHaveTextAsync(["Review", "In progress", "Backlog", "Done"]);

        await ChooseFromListMenuAsync("Review", "Rename");
        var input = ListNamed("Review").GetByLabel("List name").Locator("input");
        await input.FillAsync("Checking");
        await input.PressAsync("Enter");
        await Expect(names).ToHaveTextAsync(["Checking", "In progress", "Backlog", "Done"]);
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Without_signing_in_there_is_only_the_sign_in_page()
    {
        await _page.GotoAsync("boards/11111111-1111-1111-1111-111111111111");
        await Expect(Id("login-submit")).ToBeVisibleAsync();
        await Expect(Id("board-title")).ToHaveCountAsync(0);
        Assert.Matches(new Regex("/login\\?returnUrl="), _page.Url);

        await Input("login-email").FillAsync("alice@example.test");
        await Input("login-password").FillAsync("wrong");
        await Id("login-submit").ClickAsync();
        await Expect(_page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "not correct" })).ToBeVisibleAsync();

        await _page.GotoAsync("somewhere-else");
        await Expect(Id("login-submit")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Escape_in_a_field_or_list_inside_the_dialog_does_not_throw_the_edits_away()
    {
        await OpenSeededBoardAsync();
        await CardNamed("Write the redirect map").ClickAsync();
        var dialog = Id("card-dialog");
        await Input("card-dialog-title").FillAsync("Edited");

        await Button(dialog, "Add an item").ClickAsync();
        await dialog.GetByLabel("New item").Locator("input").PressAsync("Escape");
        await Expect(dialog.GetByLabel("New item")).ToHaveCountAsync(0);

        await Id("card-dialog-list").ClickAsync();
        await _page.Keyboard.PressAsync("Escape");

        await Expect(Input("card-dialog-title")).ToHaveValueAsync("Edited");

        // With nothing else open, Escape cancels the dialog.
        await Input("card-dialog-title").PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(CardNamed("Write the redirect map")).ToBeVisibleAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Losing_access_to_the_open_board_or_the_session_is_explained()
    {
        await OpenSeededBoardAsync();
        await CardNamed("Write the redirect map").ClickAsync();
        await Expect(Id("card-dialog")).ToBeVisibleAsync();

        // As if the owner removed this user while they were looking at the board.
        await using (var scope = _app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.BoardMembers.ExecuteDeleteAsync(TestContext.Current.CancellationToken);
        }

        await Id("card-dialog-save").ClickAsync();
        await Expect(_page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("This board is no longer available to you.");

        await _page.GotoAsync("");
        await Expect(Id("board-create")).ToBeVisibleAsync();
        await _context.ClearCookiesAsync();
        await Id("board-create").ClickAsync();
        await Input("board-name-input").FillAsync("Too late");
        await Id("board-create-submit").ClickAsync();
        await Expect(Id("login-submit")).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("%20%2F%2Fevil.example")]
    [InlineData("%09%2F%2Fevil.example")]
    [InlineData("%2F%2Fevil.example")]
    [InlineData("%5C%5Cevil.example")]
    [InlineData("https%3A%2F%2Fevil.example")]
    public async Task Signing_in_never_leads_out_of_the_application(string returnUrl)
    {
        var home = _app.ClientOptions.BaseAddress.ToString();
        var outside = new List<string>();
        await _context.RouteAsync(url => !url.StartsWith(home), route =>
        {
            outside.Add(route.Request.Url);
            return route.FulfillAsync(new() { Body = "another site" });
        });

        await _page.GotoAsync($"login?returnUrl={returnUrl}");
        await Input("login-email").FillAsync("alice@example.test");
        await Input("login-password").FillAsync("Passw0rd!");
        await Id("login-submit").ClickAsync();

        // The overview only appears if the browser stayed; the sign-out button can show a moment before it leaves.
        await Expect(Id("board-tile")).ToHaveCountAsync(1);
        Assert.Empty(outside);
        Assert.StartsWith(home, _page.Url);
    }

    // Typed key by key: filling a field replaces its text and would hide a box that was not emptied.
    [Fact]
    public async Task Fields_used_again_and_again_start_empty_each_time()
    {
        await OpenSeededBoardAsync();
        await CardNamed("Write the redirect map").ClickAsync();
        var dialog = Id("card-dialog");

        await Button(dialog, "Add an item").ClickAsync();
        await Expect(dialog.GetByLabel("New item").Locator("input")).ToBeFocusedAsync();
        foreach (var text in new[] { "First", "Second", "Third" })
        {
            await _page.Keyboard.TypeAsync(text);
            await _page.Keyboard.PressAsync("Enter");
            await Expect(dialog.GetByLabel("New item").Locator("input")).ToHaveValueAsync("");
            await Expect(dialog.GetByLabel("New item").Locator("input")).ToBeFocusedAsync();
        }

        await Expect(dialog.Locator(".checklist-item")).ToHaveTextAsync(["First", "Second", "Third"]);

        await Button(dialog, "Add a label").ClickAsync();
        var labelName = dialog.Locator(".new-label input").First;
        foreach (var name in new[] { "Alpha", "Beta" })
        {
            await labelName.ClickAsync();
            await _page.Keyboard.TypeAsync(name);
            await _page.Keyboard.PressAsync("Enter");
            await Expect(dialog.Locator(".chosen-labels")).ToContainTextAsync(name);
            await Expect(labelName).ToHaveValueAsync("");
        }

        await Button(dialog.Locator(".card-footer"), "Cancel").ClickAsync();
        await Button(_page.Locator(".board-header"), "Members").ClickAsync();
        var email = _page.Locator(".member-add input");
        await email.ClickAsync();
        await _page.Keyboard.TypeAsync("carol@example.test");
        await _page.Keyboard.PressAsync("Enter");
        await Expect(_page.Locator(".member-list li")).ToHaveCountAsync(3);
        await Expect(email).ToHaveValueAsync("");
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task Moving_cards_in_a_filtered_list_does_not_jump_past_the_hidden_ones()
    {
        var alice = await _app.SignInAsync("alice");
        var board = await alice.GetSeededBoardAsync();
        board = await alice.SendForBoardAsync(
            HttpMethod.Post, $"/api/boards/{board.Id}/lists", new CreateListRequest("Sorting"));
        foreach (var title in new[] { "Shown one", "Shown two", "Other" })
        {
            await alice.SendForBoardAsync(
                HttpMethod.Post, $"/api/boards/{board.Id}/lists/{board.List("Sorting").Id}/cards",
                new CreateCardRequest(title));
        }

        await SignInAsync("alice");
        await Id("board-tile").First.ClickAsync();
        await Input("filter-text").FillAsync("shown");
        await CardNamed("Shown one").FocusAsync();
        await PressAndSaveAsync("Alt+ArrowDown");
        await Input("filter-text").FillAsync("");
        await ExpectCardsAsync("Sorting", "Shown two", "Shown one", "Other");

        // Dropped under the last card that is shown: still above the hidden one.
        await Input("filter-text").FillAsync("shown");
        await DragAsync("Shown two", ListNamed("Sorting").GetByTestId("card-add"));
        await Input("filter-text").FillAsync("");
        await ExpectCardsAsync("Sorting", "Shown one", "Shown two", "Other");
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task A_drag_given_up_with_Escape_does_not_open_the_card()
    {
        await OpenSeededBoardAsync();
        var card = CardNamed("Write the redirect map");
        var box = (await card.BoundingBoxAsync())!;

        await _page.Mouse.MoveAsync(box.X + 40, box.Y + 20);
        await _page.Mouse.DownAsync();
        await _page.Mouse.MoveAsync(box.X + 400, box.Y + 120, new() { Steps = 8 });
        await _page.Keyboard.PressAsync("Escape");
        await _page.Mouse.MoveAsync(box.X + 40, box.Y + 20, new() { Steps = 8 });
        await _page.Mouse.UpAsync();

        await _page.WaitForTimeoutAsync(1000);
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
        await card.ClickAsync();
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Focus_stays_near_where_the_user_was_working()
    {
        await OpenSeededBoardAsync();
        var backlog = ListNamed("Backlog");

        await backlog.GetByTestId("card-add").ClickAsync();
        await backlog.GetByTestId("card-title-input").Locator("input").PressAsync("Escape");
        await Expect(backlog.GetByTestId("card-add")).ToBeFocusedAsync();

        await Id("list-add").ClickAsync();
        await Input("list-name-input").PressAsync("Escape");
        await Expect(Id("list-add")).ToBeFocusedAsync();

        await ChooseFromListMenuAsync("Review", "Move left");
        await Expect(ListNamed("Review").Locator(".list-menu-button")).ToBeFocusedAsync();

        await CardNamed("Write the redirect map").ClickAsync();
        var dialog = Id("card-dialog");
        await Button(dialog, "Add an item").ClickAsync();
        await dialog.GetByLabel("New item").Locator("input").PressAsync("Escape");
        await Expect(Button(dialog, "Add an item")).ToBeFocusedAsync();
        await dialog.Locator(".label-button").ClickAsync();
        await Expect(Button(dialog, "Add a label")).ToBeFocusedAsync();

        // The card is gone afterwards, so its neighbour takes over.
        await Id("card-dialog-remove").ClickAsync();
        await Expect(CardNamed("Choose an analytics tool")).ToBeFocusedAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task A_card_hidden_by_the_filter_as_soon_as_it_is_added_is_pointed_out()
    {
        await OpenSeededBoardAsync();
        await Input("filter-text").FillAsync("blog");

        await ListNamed("Backlog").GetByTestId("card-add").ClickAsync();
        await ListNamed("Backlog").GetByTestId("card-title-input").Locator("input").FillAsync("Book room");
        await ListNamed("Backlog").GetByTestId("card-add-submit").ClickAsync();

        await Expect(_page.Locator(".board-notice")).ToContainTextAsync("hidden by the filter");
        await Button(_page.Locator(".board-notice"), "Clear filter").ClickAsync();
        await Expect(CardNamed("Book room")).ToBeVisibleAsync();
        Assert.Empty(_errors);
    }

    [Fact]
    public async Task An_edit_that_collides_with_someone_elses_can_still_be_saved_without_losing_either()
    {
        await OpenSeededBoardAsync();
        await CardNamed("Design the pricing page").ClickAsync();
        var dialog = Id("card-dialog");
        await Id("card-dialog-description").Locator("textarea").FillAsync("My description");

        // Meanwhile Bob ticks an item on the same card.
        var bob = await _app.SignInAsync("bob");
        var board = await bob.GetSeededBoardAsync();
        var card = board.Card("Design the pricing page");
        await bob.SendForBoardAsync(
            HttpMethod.Put,
            $"/api/boards/{board.Id}/cards/{card.Id}",
            card.Unchanged() with { Checklist = [.. card.Checklist.Select(i => i with { IsDone = true })] });

        await Id("card-dialog-save").ClickAsync();
        await Expect(dialog.Locator(".form-error")).ToContainTextAsync("Someone else changed this card");
        await Expect(dialog.Locator(".checklist-header")).ToContainTextAsync("5 of 5");
        await Expect(Id("card-dialog-description").Locator("textarea")).ToHaveValueAsync("My description");

        await Id("card-dialog-save").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        var saved = (await bob.GetSeededBoardAsync()).Card("Design the pricing page");
        Assert.Equal("My description", saved.Description);
        Assert.All(saved.Checklist, item => Assert.True(item.IsDone));
    }

    private ILocator Id(string testId) => _page.GetByTestId(testId);

    /// <summary>The native input inside a Fluent field.</summary>
    private ILocator Input(string testId) => Id(testId).Locator("input");

    private ILocator ListNamed(string name) => _page.Locator($"[data-testid=list][data-list-name=\"{name}\"]");

    private ILocator CardNamed(string title) => _page.Locator($"[data-testid=card][data-card-title=\"{title}\"]");

    private static ILocator Button(ILocator within, string text) =>
        within.Locator("fluent-button:visible").Filter(new() { HasText = text });

    private ILocator LabelFilter(string label) => _page.Locator("fluent-toggle-button").Filter(new() { HasText = label });

    private Task ExpectCardsAsync(string list, params string[] titles) =>
        Expect(ListNamed(list).Locator(".card-title")).ToHaveTextAsync(titles);

    private async Task SignInAsync(string user)
    {
        await _page.GotoAsync("");
        await Input("login-email").FillAsync($"{user}@example.test");
        await Input("login-password").FillAsync("Passw0rd!");
        await Id("login-submit").ClickAsync();
        await Expect(Id("logout")).ToBeVisibleAsync();
    }

    private async Task OpenSeededBoardAsync()
    {
        await SignInAsync("alice");
        await Id("board-tile").Filter(new() { HasText = "Website relaunch" }).ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(8);
    }

    private async Task ChooseListAsync(string name)
    {
        await Id("card-dialog-list").ClickAsync();
        await Id("card-dialog-list").Locator("fluent-option").Filter(new() { HasText = name }).ClickAsync();
    }

    private async Task ChooseFromListMenuAsync(string list, string item)
    {
        await ListNamed(list).Locator(".list-menu-button").ClickAsync();
        await ListNamed(list).Locator("fluent-menu-item").Filter(new() { HasText = item }).ClickAsync();
    }

    // Moves are shown before they are saved, so wait for the server before looking or reloading.
    private Task DragAsync(string card, ILocator target) =>
        _page.RunAndWaitForResponseAsync(() => CardNamed(card).DragToAsync(target), r => r.Url.EndsWith("/move"));

    private Task PressAndSaveAsync(string key) =>
        _page.RunAndWaitForResponseAsync(() => _page.Keyboard.PressAsync(key), r => r.Url.EndsWith("/move"));
}
