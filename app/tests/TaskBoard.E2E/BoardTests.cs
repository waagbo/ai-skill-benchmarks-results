using Microsoft.Playwright;
using TaskBoard.TestSupport;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E;

public class BoardTests(Postgres postgres) : BrowserTest(postgres)
{
    [Fact]
    public async Task Cards_show_labels_due_date_progress_and_people()
    {
        await OpenBoardAsync();
        var blog = Card("Move the blog to the new CMS");

        await Expect(blog).ToContainTextAsync("Development");
        await Expect(blog).ToContainTextAsync("overdue");
        await Expect(blog).ToContainTextAsync("6 of 9");
        await Expect(blog.Locator("fluent-avatar")).ToHaveCountAsync(2);
        await Expect(Card("Design the pricing page")).Not.ToContainTextAsync("overdue");
        await Expect(Id("list")).ToHaveCountAsync(4);
    }

    [Fact]
    public async Task Cards_are_dragged_within_and_between_lists()
    {
        await OpenBoardAsync();

        await Card("Collect customer quotes").DragToAsync(Card("Write the redirect map"));
        await AssertCardsAsync("Backlog", "Collect customer quotes", "Write the redirect map", "Choose an analytics tool");

        await Card("Collect customer quotes").DragToAsync(Card("Choose an analytics tool"));
        await AssertCardsAsync("Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");

        await Card("Write the redirect map").DragToAsync(Card("Contact form with spam filter"));
        await AssertCardsAsync("Review", "Accessibility audit", "Write the redirect map", "Contact form with spam filter");

        // Onto the list itself: its heading, not a card.
        await Card("Accessibility audit").DragToAsync(List("Done").GetByRole(AriaRole.Heading));
        await AssertCardsAsync("Done", "Set up the staging environment", "Accessibility audit");
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("Moved Accessibility audit to Done");

        await Page.ReloadAsync();
        await AssertCardsAsync("Done", "Set up the staging environment", "Accessibility audit");
        await AssertCardsAsync("Review", "Write the redirect map", "Contact form with spam filter");
    }

    [Fact]
    public async Task A_card_is_dragged_into_an_empty_list()
    {
        await OpenBoardAsync();
        await Id("list-add").ClickAsync();
        await Field("list-name-input").FillAsync("Parked");
        await Id("list-add-submit").ClickAsync();

        await Card("Write the redirect map").DragToAsync(List("Parked"));

        await AssertCardsAsync("Parked", "Write the redirect map");
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("to Parked, place 1.");
        await Page.ReloadAsync();
        await AssertCardsAsync("Parked", "Write the redirect map");
    }

    [Fact]
    public async Task Cards_move_with_the_keyboard_and_keep_the_focus()
    {
        await OpenBoardAsync();
        await Card("Write the redirect map").FocusAsync();

        await Page.Keyboard.PressAsync("Alt+ArrowDown");
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("to Backlog, place 2.");
        await AssertCardsAsync("Backlog", "Choose an analytics tool", "Write the redirect map", "Collect customer quotes");
        await Expect(Card("Write the redirect map")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Alt+ArrowRight");
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("to In progress, place 2.");
        await AssertCardsAsync("In progress", "Design the pricing page", "Write the redirect map", "Move the blog to the new CMS");
        await Expect(Card("Write the redirect map")).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Alt+ArrowUp");
        // The move shows at once; wait for the server's answer before reloading.
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("to In progress, place 1.");
        await Page.ReloadAsync();
        await AssertCardsAsync("In progress", "Write the redirect map", "Design the pricing page", "Move the blog to the new CMS");

        await Card("Write the redirect map").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task The_filter_narrows_the_cards_by_text_and_label()
    {
        await OpenBoardAsync();

        await Field("filter-text").FillAsync("the");
        await Expect(Id("card")).ToHaveCountAsync(4);
        await Button("Content").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(2);
        await Field("filter-text").FillAsync("");
        await Expect(Id("card")).ToHaveCountAsync(3);
        await Button("✓ Content").ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(8);
    }

    [Fact]
    public async Task Lists_are_renamed_and_reordered_from_their_menu()
    {
        await OpenBoardAsync();

        await Button("Actions for list Done").ClickAsync();
        await Page.Locator("fluent-menu-item:visible").Filter(new() { HasText = "Move left" }).ClickAsync();
        await Expect(Id("list").Nth(2)).ToHaveAttributeAsync("data-list-name", "Done");

        await Button("Actions for list Done").ClickAsync();
        await Page.Locator("fluent-menu-item:visible").Filter(new() { HasText = "Rename" }).ClickAsync();
        var name = List("Done").GetByRole(AriaRole.Textbox);
        await name.FillAsync("Shipped");
        await name.PressAsync("Enter");

        await Page.ReloadAsync();
        await Expect(Id("list").Nth(2)).ToHaveAttributeAsync("data-list-name", "Shipped");
    }

    [Fact]
    public async Task The_owner_adds_and_removes_a_member()
    {
        await OpenBoardAsync();
        await Button("Members").ClickAsync();

        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Add a member by email" }).FillAsync("carol@example.test");
        await Button("Add").ClickAsync();
        await Expect(Button("Remove Carol Dahl")).ToBeVisibleAsync();

        await Button("Remove Carol Dahl").ClickAsync();
        await Button("Yes, remove").ClickAsync();
        await Expect(Button("Remove Carol Dahl")).ToHaveCountAsync(0);
        await Button("Close").ClickAsync();
        await Expect(Id("card").First).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_member_sees_the_members_but_cannot_manage_them()
    {
        await OpenBoardAsync("bob");
        await Button("Members").ClickAsync();

        await Expect(Page.GetByText("alice@example.test")).ToBeVisibleAsync();
        await Expect(Button("Remove Alice Berg")).ToHaveCountAsync(0);
        await Expect(Button("Delete board")).ToHaveCountAsync(0);
        await Expect(Button("Add")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_failed_add_says_so_and_keeps_what_was_typed()
    {
        await OpenBoardAsync();
        await List("Done").GetByTestId("card-add").ClickAsync();
        await Field("card-title-input").FillAsync("Celebrate");
        await Page.RouteAsync("**/cards", route => route.AbortAsync());
        await Id("card-add-submit").ClickAsync();

        await Expect(List("Done").GetByRole(AriaRole.Alert)).ToContainTextAsync("could not be reached");
        await Expect(Field("card-title-input")).ToHaveValueAsync("Celebrate");

        await Page.UnrouteAsync("**/cards");
        await Id("card-add-submit").ClickAsync();
        await AssertCardsAsync("Done", "Set up the staging environment", "Celebrate");
    }
}
