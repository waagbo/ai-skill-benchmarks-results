using Microsoft.Playwright;
using TaskBoard.Data.Tests;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Client.Tests;

public class BoardTests(PostgresFixture postgres, BrowserFixture browser) : BrowserTest(postgres, browser)
{
    [Fact]
    public async Task The_seeded_board_shows_what_each_card_has()
    {
        await OpenSeededBoardAsync(Page);

        await Expect(Page.GetByTestId("list").Locator("h2")).ToHaveTextAsync(["Backlog", "In progress", "Review", "Done"]);
        await ExpectCardsAsync(Page, "In progress", "Design the pricing page", "Move the blog to the new CMS");

        var blog = Card(Page, "Move the blog to the new CMS");
        await Expect(blog.Locator(".label")).ToHaveTextAsync(["Development", "Content"]);
        await Expect(blog.Locator(".checklist-badge")).ToContainTextAsync("6 of 9");
        await Expect(blog.Locator("fluent-avatar")).ToHaveCountAsync(2);
        await Expect(blog.Locator(".due")).ToContainTextAsync("overdue");

        // Only the card with a date in the past stands out.
        await Expect(Page.Locator(".due.overdue")).ToHaveCountAsync(1);
        await Expect(Card(Page, "Design the pricing page").Locator(".due")).Not.ToContainTextAsync("overdue");
    }

    [Fact]
    public async Task A_new_board_gets_lists_and_cards_which_stay_after_a_reload()
    {
        await SignInAsync(Page);
        await Page.GetByTestId("board-create").ClickAsync();
        await Input(Page, "board-name-input").FillAsync("Office move");
        await Page.GetByTestId("board-create-submit").ClickAsync();
        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync("Office move");

        foreach (var name in new[] { "To do", "Doing" })
        {
            await Page.GetByTestId("list-add").ClickAsync();
            await Input(Page, "list-name-input").FillAsync(name);
            await Page.GetByTestId("list-add-submit").ClickAsync();
            await Expect(List(Page, name)).ToBeVisibleAsync();
        }

        foreach (var title in new[] { "Order boxes", "Book a van" })
        {
            await List(Page, "To do").GetByTestId("card-add").ClickAsync();
            await Input(Page, "card-title-input").FillAsync(title);
            await Page.GetByTestId("card-add-submit").ClickAsync();
            await Expect(Card(Page, title)).ToBeVisibleAsync();
        }

        await Page.ReloadAsync();
        await ExpectCardsAsync(Page, "To do", "Order boxes", "Book a van");
        await ExpectCardsAsync(Page, "Doing");

        await Page.GotoAsync("");
        await Expect(Page.GetByTestId("board-tile")).ToHaveCountAsync(2);
    }

    [Fact]
    public async Task Lists_can_be_renamed_and_moved_again_and_again()
    {
        await OpenSeededBoardAsync(Page);
        var names = Page.GetByTestId("list").Locator("h2");

        await Page.GetByLabel("Actions for list Review").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move left");
        await Expect(names).ToHaveTextAsync(["Backlog", "Review", "In progress", "Done"]);

        // The menu of a list that has moved still works.
        await Page.GetByLabel("Actions for list Review").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move left");
        await Expect(names).ToHaveTextAsync(["Review", "Backlog", "In progress", "Done"]);
        await Page.GetByLabel("Actions for list Backlog").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move right");
        await Expect(names).ToHaveTextAsync(["Review", "In progress", "Backlog", "Done"]);

        await Page.GetByLabel("Actions for list Done").ClickAsync();
        await ChooseFromMenuAsync(Page, "Rename");
        var name = List(Page, "Done").Locator("header input");
        await name.FillAsync("Shipped");
        await name.PressAsync("Enter");
        await Expect(List(Page, "Shipped")).ToBeVisibleAsync();

        await Page.ReloadAsync();
        await Expect(names).ToHaveTextAsync(["Review", "In progress", "Backlog", "Shipped"]);
    }

    [Fact]
    public async Task The_owner_deletes_a_board_after_confirming()
    {
        await OpenSeededBoardAsync(Page);

        await Page.GetByLabel("Board actions").ClickAsync();
        await ChooseFromMenuAsync(Page, "Delete board");
        await Button(Page.Locator("fluent-dialog"), "Cancel").ClickAsync();
        await Expect(Page.Locator("fluent-dialog")).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("board-title")).ToBeVisibleAsync();

        await Page.GetByLabel("Board actions").ClickAsync();
        await ChooseFromMenuAsync(Page, "Delete board");
        await Button(Page.Locator("fluent-dialog"), "Delete board").ClickAsync();

        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("board-tile")).ToHaveCountAsync(0);
    }

    // The confirmation of the library reads its message as HTML.
    [Fact]
    public async Task A_board_with_markup_in_its_name_can_be_deleted()
    {
        const string Name = "<img src=x onerror=alert(1)>";
        await SignInAsync(Page);
        await Page.GetByTestId("board-create").ClickAsync();
        await Input(Page, "board-name-input").FillAsync(Name);
        await Page.GetByTestId("board-create-submit").ClickAsync();
        await Expect(Page.GetByTestId("board-title")).ToHaveTextAsync(Name);

        await Page.GetByLabel("Board actions").ClickAsync();
        await ChooseFromMenuAsync(Page, "Delete board");
        await Button(Page.Locator("fluent-dialog"), "Delete board").ClickAsync();

        await Expect(Page.GetByTestId("board-tile")).ToContainTextAsync(["Website relaunch"]);
    }

    [Fact]
    public async Task The_filter_takes_text_and_any_of_the_selected_labels()
    {
        await OpenSeededBoardAsync(Page);
        var titles = Page.Locator(".card-title");
        var filter = Input(Page, "filter-text");
        ILocator Label(string name) => Page.Locator("fluent-toggle-button", new() { HasText = name });

        await filter.FillAsync("PRICING");
        await Expect(titles).ToHaveTextAsync(["Design the pricing page"]);

        // Only the description of this card has the word.
        await filter.FillAsync("comparison");
        await Expect(titles).ToHaveTextAsync(["Design the pricing page"]);
        await filter.FillAsync("");

        await Label("Marketing").ClickAsync();
        await Label("Research").ClickAsync();
        await Expect(titles).ToHaveTextAsync(
            ["Choose an analytics tool", "Collect customer quotes", "Accessibility audit"]);

        await filter.FillAsync("audit");
        await Expect(titles).ToHaveTextAsync(["Accessibility audit"]);

        await filter.FillAsync("");
        await Label("Marketing").ClickAsync();
        await Label("Research").ClickAsync();
        await Expect(titles).ToHaveCountAsync(8);
    }

    [Fact]
    public async Task The_colours_stay_light_when_the_system_is_dark()
    {
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await OpenSeededBoardAsync(Page);
        var card = Card(Page, "Write the redirect map");
        const string Dark = "rgb(36, 36, 36)";

        await Expect(card).ToHaveCSSAsync("color", Dark);
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Light });
        await Page.EmulateMediaAsync(new() { ColorScheme = ColorScheme.Dark });
        await Expect(card).ToHaveCSSAsync("color", Dark);
    }

    [Fact]
    public async Task Text_boxes_have_names_for_screen_readers()
    {
        await OpenSeededBoardAsync(Page);
        await Expect(Box("Filter cards by text")).ToBeVisibleAsync();
        await Page.GetByTestId("list-add").ClickAsync();
        await Expect(Box("Name of the new list")).ToBeVisibleAsync();
        await List(Page, "Backlog").GetByTestId("card-add").ClickAsync();
        await Expect(Box("Title of the new card")).ToBeVisibleAsync();

        var dialog = await OpenCardAsync(Page, "Design the pricing page");
        await Expect(Box("Title")).ToBeVisibleAsync();
        await Button(dialog, "Add an item").ClickAsync();
        await Expect(Box("New checklist item")).ToBeVisibleAsync();
        await dialog.GetByLabel("Rename item Review with sales").ClickAsync();
        await Expect(Box("Text of the item")).ToBeVisibleAsync();

        ILocator Box(string name) => Page.GetByRole(AriaRole.Textbox, new() { Name = name, Exact = true });
    }

    [Fact]
    public async Task A_card_form_stays_open_when_a_card_for_another_list_arrives()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/cards", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        var backlog = List(Page, "Backlog");
        await backlog.GetByTestId("card-add").ClickAsync();
        await backlog.GetByTestId("card-title-input").Locator("input").FillAsync("First");
        await backlog.GetByTestId("card-add-submit").ClickAsync();

        var done = List(Page, "Done");
        await done.GetByTestId("card-add").ClickAsync();
        var second = done.GetByTestId("card-title-input").Locator("input");
        await second.FillAsync("Second");
        release.SetResult();

        await Expect(Card(Page, "First")).ToBeVisibleAsync();
        await Expect(second).ToHaveValueAsync("Second");
        await Expect(second).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_list_that_is_moved_twice_in_a_row_moves_two_places()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        var names = Page.Locator(".list-header h2");
        var saved = new SemaphoreSlim(0);
        Page.Response += (_, response) =>
        {
            if (response.Url.EndsWith("/position") && response.Ok)
            {
                saved.Release();
            }
        };

        await Page.GetByLabel("Actions for list Backlog").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move right");
        await Expect(names).ToHaveTextAsync(["In progress", "Backlog", "Review", "Done"]);
        // The focus stays with the list, before the server has answered.
        await Expect(Page.GetByLabel("Actions for list Backlog")).ToBeFocusedAsync();
        await Page.GetByLabel("Actions for list Backlog").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move right");
        await Expect(names).ToHaveTextAsync(["In progress", "Review", "Backlog", "Done"]);
        release.SetResult();

        for (var move = 0; move < 2; move++)
        {
            Assert.True(await saved.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        }

        await Page.ReloadAsync();
        await Expect(names).ToHaveTextAsync(["In progress", "Review", "Backlog", "Done"]);
    }

    [Fact]
    public async Task A_dialog_does_not_stay_open_over_another_page()
    {
        await OpenSeededBoardAsync(Page);
        await Page.Locator("#members-button").ClickAsync();
        await Expect(Page.Locator("fluent-dialog .member-list")).ToBeVisibleAsync();

        await Page.GoBackAsync();

        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        await Expect(Page.Locator(".member-list")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task Closing_the_form_for_a_new_board_keeps_the_keyboard_where_it_was()
    {
        await SignInAsync(Page);
        await Page.GetByTestId("board-create").ClickAsync();
        await Expect(Page.GetByTestId("board-name-input").Locator("input")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");

        await Expect(Page.GetByTestId("board-create")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task A_list_can_be_renamed_while_its_move_is_being_saved()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await Page.GetByLabel("Actions for list Backlog").ClickAsync();
        await ChooseFromMenuAsync(Page, "Move right");
        await Expect(Page.GetByLabel("Actions for list Backlog")).ToBeFocusedAsync();
        await Page.GetByLabel("Actions for list Backlog").ClickAsync();
        await ChooseFromMenuAsync(Page, "Rename");
        var name = Page.Locator(".list-header input");
        await Expect(name).ToBeFocusedAsync();

        await Page.RunAndWaitForResponseAsync(
            () =>
            {
                release.SetResult();
                return Task.CompletedTask;
            },
            response => response.Url.EndsWith("/position"));

        await Page.WaitForTimeoutAsync(500);
        await Expect(name).ToBeFocusedAsync();
    }

    [Fact]
    public async Task Nothing_can_be_typed_into_a_form_that_is_about_to_close()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/cards", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        var backlog = List(Page, "Backlog");
        await backlog.GetByTestId("card-add").ClickAsync();
        var title = backlog.GetByTestId("card-title-input").Locator("input");
        await title.FillAsync("First");
        await backlog.GetByTestId("card-add-submit").ClickAsync();

        await Expect(title).Not.ToBeEditableAsync();
        release.SetResult();
        await Expect(Card(Page, "First")).ToBeVisibleAsync();
    }
}
