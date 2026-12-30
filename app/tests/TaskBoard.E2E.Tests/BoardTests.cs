using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E.Tests;

public class BoardTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Lists_and_cards_are_added_and_survive_a_reload()
    {
        var board = await NewBoard("To do", "Done");
        await AddCards("To do", "First", "Second");

        // Enter works as well as the submit button.
        await List("Done").GetByTestId("card-add").ClickAsync();
        await List("Done").Locator("[data-testid=card-title-input] input").FillAsync("Third");
        await List("Done").Locator("[data-testid=card-title-input] input").PressAsync("Enter");
        await Expect(Card("Third")).ToBeVisibleAsync();

        await Page.ReloadAsync();

        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync(board);
        await ExpectLists("To do", "Done");
        await ExpectCards("To do", "First", "Second");
        await ExpectCards("Done", "Third");
        await Page.GotoAsync("/");
        await Expect(Page.GetByTestId("board-tile").Filter(new() { HasText = board })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Lists_are_renamed_and_reordered_from_their_menu()
    {
        await NewBoard("One", "Two", "Three");

        await IconButton("Actions for Three").ClickAsync();
        await MenuItem("Move list left").ClickAsync();
        await ExpectLists("One", "Three", "Two");

        // The menu of a list that has moved still works.
        await IconButton("Actions for Three").ClickAsync();
        await MenuItem("Move list left").ClickAsync();
        await ExpectLists("Three", "One", "Two");

        await IconButton("Actions for One").ClickAsync();
        await MenuItem("Rename list").ClickAsync();
        await Page.Locator("fluent-text-input[aria-label=\"List name\"] input").FillAsync("First");
        await Button("Rename").ClickAsync();

        await ExpectLists("Three", "First", "Two");
        await Page.ReloadAsync();
        await ExpectLists("Three", "First", "Two");
    }

    [Fact]
    public async Task The_filter_hides_cards_by_text_and_by_label()
    {
        await NewBoard("To do");
        await AddCards("To do", "Design the logo", "Write the copy", "Book the venue");
        await OpenCard("Write the copy");
        await CreateLabel("Words", "Teal");
        await SaveCard();

        await Input("filter-text").FillAsync("the l");
        await ExpectCards("To do", "Design the logo");
        await Input("filter-text").FillAsync("");
        await ExpectCards("To do", "Design the logo", "Write the copy", "Book the venue");

        var words = Page.Locator(".label-filter fluent-toggle-button", new() { HasTextString = "Words" });
        await words.ClickAsync();
        await ExpectCards("To do", "Write the copy");
        await Expect(words).ToContainTextAsync("✓");

        await words.PressAsync("Enter");
        await ExpectCards("To do", "Design the logo", "Write the copy", "Book the venue");
    }

    [Fact]
    public async Task The_owner_adds_and_removes_members()
    {
        var board = await NewBoard();
        var carol = await NewBrowser();
        await SignIn(carol, "carol");

        await Button("Members").ClickAsync();
        var email = Page.GetByRole(Microsoft.Playwright.AriaRole.Textbox, new() { Name = "Email address of the new member" });
        await email.FillAsync("nobody@example.test");
        await Button("Add member").ClickAsync();
        await Expect(Page.GetByText("No user has this email address.")).ToBeVisibleAsync();
        await email.FillAsync("");
        await email.PressSequentiallyAsync("carol@example.test");
        await email.PressAsync("Enter");
        await Expect(IconButton("Remove Carol Dahl")).ToBeVisibleAsync();
        await Expect(email).ToHaveValueAsync("");

        await carol.ReloadAsync();
        var tile = carol.GetByTestId("board-tile").Filter(new() { HasText = board });
        await tile.ClickAsync();
        await Expect(carol.GetByTestId("board-title")).ToHaveTextAsync(board);

        await IconButton("Remove Carol Dahl").ClickAsync();
        await Expect(IconButton("Remove Carol Dahl")).ToHaveCountAsync(0);
        await carol.ReloadAsync();
        await Expect(carol.GetByText("you have no access to it")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_owner_deletes_a_board_and_restores_it()
    {
        var board = await NewBoard("Kept");

        await IconButton("Board actions").ClickAsync();
        await MenuItem("Delete board").ClickAsync();
        await Page.Locator("fluent-dialog fluent-button:visible", new() { HasTextString = "Delete" }).ClickAsync();

        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("board-tile").Filter(new() { HasText = board })).ToHaveCountAsync(0);

        await IconButton($"Restore {board}").ClickAsync();
        await Page.GetByTestId("board-tile").Filter(new() { HasText = board }).ClickAsync();
        await ExpectLists("Kept");
    }

    [Fact]
    public async Task A_sign_out_that_fails_says_that_you_are_still_signed_in()
    {
        await SignIn();
        await Page.RouteAsync("**/api/auth/logout", route => route.AbortAsync());

        await Page.GetByTestId("logout").ClickAsync();

        await Expect(Page.GetByText("You are still signed in.")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("logout")).ToBeVisibleAsync();
    }

    private async Task CreateLabel(string name, string color)
    {
        await Button("Add a label").ClickAsync();
        await Page.GetByRole(Microsoft.Playwright.AriaRole.Textbox, new() { Name = "New label" }).FillAsync(name);
        await Page.Locator(".swatches fluent-toggle-button", new() { HasTextString = color }).ClickAsync();
        await Button("Create label").ClickAsync();
        await Expect(Dialog.Locator(".card-labels .label", new() { HasTextString = name })).ToBeVisibleAsync();
    }
}
