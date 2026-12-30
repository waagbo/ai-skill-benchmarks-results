using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2ETests;

/// <summary>Reads the seeded board and does not change it.</summary>
public class SeededBoardTests(RunningApp app) : BrowserTest(app)
{
    [Fact]
    public async Task The_board_shows_lists_and_cards_with_their_details()
    {
        await OpenSeededBoardAsync();

        await Expect(Id("list")).ToHaveCountAsync(4);
        await Expect(TitlesIn("In progress")).ToHaveTextAsync(
            ["Design the pricing page", "Move the blog to the new CMS"]);
        var blog = Card("Move the blog to the new CMS");
        await Expect(blog.Locator(".label-chip")).ToHaveTextAsync(["Development", "Content"]);
        await Expect(blog.Locator(".card-due.overdue")).ToContainTextAsync("overdue");
        await Expect(blog).ToContainTextAsync("6 of 9");
        await Expect(blog.GetByRole(AriaRole.Img, new() { Name = "Alice Berg" })).ToBeVisibleAsync();
        await Expect(blog.GetByRole(AriaRole.Img, new() { Name = "Bob Lind" })).ToBeVisibleAsync();
        await Expect(Card("Design the pricing page").Locator(".card-due.overdue")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task The_filter_narrows_cards_by_text_and_by_label()
    {
        await OpenSeededBoardAsync();
        var design = Page.Locator("fluent-button.filter-chip", new() { HasText = "Design" });
        var marketing = Page.Locator("fluent-button.filter-chip", new() { HasText = "Marketing" });

        await Input("filter-text").FillAsync("blog");
        await Expect(Id("card")).ToHaveCountAsync(1);
        await Expect(Card("Move the blog to the new CMS")).ToBeVisibleAsync();

        await Input("filter-text").FillAsync("");
        await design.ClickAsync();
        await Expect(design).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(Id("card")).ToHaveCountAsync(2);

        await marketing.ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(3);

        await Input("filter-text").FillAsync("audit");
        await Expect(Id("card")).ToHaveCountAsync(1);

        await Input("filter-text").FillAsync("");
        await design.ClickAsync();
        await marketing.ClickAsync();
        await Expect(Id("card")).ToHaveCountAsync(8);
    }
}

/// <summary>Each test makes the board it changes.</summary>
public class BoardChangeTests(RunningApp app) : BrowserTest(app)
{
    private ILocator Button(string text) => Page.Locator("fluent-button", new() { HasText = text });

    [Fact]
    public async Task A_moved_card_or_list_can_be_moved_again()
    {
        await NewBoardAsync(("To do", ["One", "Two", "Three"]), ("Done", []));

        await MoveAsync("One", "Move down");
        await MoveAsync("One", "Move down");
        await MoveAsync("One", "Move up");
        await MoveAsync("Two", "Move down");
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["One", "Two", "Three"]);
        await SavingAsync(() => Card("Three").DragToAsync(Card("One")));
        await MoveAsync("Three", "Move down");
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["One", "Three", "Two"]);

        await MoveListAsync("To do", "Move right");
        await MoveListAsync("To do", "Move left");
        await MoveListAsync("To do", "Move right");
        await Expect(Id("list").Locator("h2")).ToHaveTextAsync(["Done", "To do"]);
    }

    private async Task MoveAsync(string card, string direction)
    {
        await Card(card).HoverAsync();
        await Page.GetByLabel($"Move card {card}").ClickAsync();
        await SavingAsync(() => Page.GetByRole(AriaRole.Menuitem, new() { Name = direction }).ClickAsync());
    }

    private async Task MoveListAsync(string list, string direction)
    {
        await Page.GetByLabel($"Actions for list {list}").ClickAsync();
        await SavingAsync(() => Page.GetByRole(AriaRole.Menuitem, new() { Name = direction }).ClickAsync());
    }

    [Fact]
    public async Task Lists_and_cards_are_added_renamed_and_reordered_and_stay_after_a_reload()
    {
        var board = await NewBoardAsync(("To do", ["First", "Second"]), ("Done", []));

        await List("To do").GetByLabel("Actions for list To do").ClickAsync();
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Rename" }).ClickAsync();
        await Page.Locator("[data-testid=list] form input").FillAsync("Doing");
        await SavingAsync(() => Page.Locator("[data-testid=list] form input").PressAsync("Enter"));
        await Expect(List("Doing")).ToBeVisibleAsync();

        await List("Done").GetByLabel("Actions for list Done").ClickAsync();
        await SavingAsync(() => Page.GetByRole(AriaRole.Menuitem, new() { Name = "Move left" }).ClickAsync());

        await Page.ReloadAsync();
        await Expect(Id("board-title")).ToHaveTextAsync(board);
        await Expect(Id("list").Locator("h2")).ToHaveTextAsync(["Done", "Doing"]);
        await Expect(TitlesIn("Doing")).ToHaveTextAsync(["First", "Second"]);

        await Page.GotoAsync("");
        await Expect(Id("board-tile").Filter(new() { HasText = board })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task A_double_press_adds_one_card()
    {
        await NewBoardAsync(("To do", []));
        await List("To do").GetByTestId("card-add").ClickAsync();
        await Input("card-title-input").FillAsync("Once");

        await Id("card-add-submit").DblClickAsync();
        await Expect(Id("card-add-submit")).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Once"]);
    }

    [Fact]
    public async Task Cards_are_dragged_within_a_list_and_between_lists()
    {
        await NewBoardAsync(("To do", ["One", "Two", "Three"]), ("Done", ["Old"]), ("Empty", []));

        await SavingAsync(() => Card("Three").DragToAsync(Card("One")));
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Three", "One", "Two"]);

        await SavingAsync(() => Card("Three").DragToAsync(Card("Two")));
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["One", "Two", "Three"]);

        await SavingAsync(() => Card("Two").DragToAsync(Card("Old")));
        await Expect(TitlesIn("Done")).ToHaveTextAsync(["Two", "Old"]);

        await SavingAsync(() => Card("One").DragToAsync(List("Empty")));

        await Page.ReloadAsync();
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Three"]);
        await Expect(TitlesIn("Done")).ToHaveTextAsync(["Two", "Old"]);
        await Expect(TitlesIn("Empty")).ToHaveTextAsync(["One"]);
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_slow_drag_lands_on_the_card_it_is_released_on()
    {
        await NewBoardAsync(("To do", ["One", "Two", "Three"]), ("Done", ["Old", "Older"]));

        // As a hand moves: in small steps, across the cards in between.
        await SavingAsync(() => DragSlowlyAsync(Card("One"), Card("Three")));
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Two", "Three", "One"]);

        await SavingAsync(() => DragSlowlyAsync(Card("Two"), Card("Older")));
        await Expect(TitlesIn("Done")).ToHaveTextAsync(["Old", "Two", "Older"]);
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Three", "One"]);
    }

    private async Task DragSlowlyAsync(ILocator card, ILocator onto)
    {
        await card.HoverAsync();
        await Page.Mouse.DownAsync();
        var box = (await onto.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(box.X + box.Width / 2, box.Y + box.Height / 2, new() { Steps = 25 });
        await Page.Mouse.UpAsync();
    }

    [Fact]
    public async Task Cards_are_moved_with_the_keyboard_alone()
    {
        await NewBoardAsync(("To do", ["One", "Two"]), ("Done", []));

        // Tab from a card reaches its move button; the menu takes arrow keys and Enter.
        await Card("Two").FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Menuitem, new() { Name = "Move up" })).ToBeFocusedAsync();
        await SavingAsync(() => Page.Keyboard.PressAsync("Enter"));

        await Expect(TitlesIn("To do")).ToHaveTextAsync(["Two", "One"]);
        await Expect(Card("Two")).ToBeFocusedAsync();
        await Expect(Page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Moved Two to To do, position 1 of 2.");

        await Page.Keyboard.PressAsync("Tab");
        await Page.Keyboard.PressAsync("Enter");
        var toDone = Page.GetByRole(AriaRole.Menuitem, new() { Name = "Move to Done" });
        await Expect(toDone).ToBeVisibleAsync();
        for (var i = 0; i < 3 && !await toDone.EvaluateAsync<bool>("e => e === document.activeElement"); i++)
        {
            await Page.Keyboard.PressAsync("ArrowDown");
        }

        await SavingAsync(() => Page.Keyboard.PressAsync("Enter"));
        await Expect(Card("Two")).ToBeFocusedAsync();

        // Enter on the card itself opens it.
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Id("card-dialog")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Id("card-dialog")).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await Expect(TitlesIn("To do")).ToHaveTextAsync(["One"]);
        await Expect(TitlesIn("Done")).ToHaveTextAsync(["Two"]);
    }

    [Fact]
    public async Task The_owner_adds_a_member_who_then_sees_the_board()
    {
        var board = await NewBoardAsync();
        await Button("Members").ClickAsync();
        await Page.Locator(".members form input").FillAsync(Carol);
        await SavingAsync(() => Page.Locator(".members form input").PressAsync("Enter"));
        await Expect(Page.Locator(".members li")).ToHaveCountAsync(2);
        await Button("Close").ClickAsync();
        await Id("logout").ClickAsync();

        await SignInAsync(Carol);
        await Id("board-tile").Filter(new() { HasText = board }).ClickAsync();
        await Expect(Id("board-title")).ToHaveTextAsync(board);
        await Button("Members").ClickAsync();
        await Expect(Page.GetByText("Only the owner can add or remove members.")).ToBeVisibleAsync();
        await Button("Close").ClickAsync();
        await Id("logout").ClickAsync();

        // Back as the owner, take the access away again, so Carol ends as the seed left her.
        await SignInAsync(Alice);
        await Id("board-tile").Filter(new() { HasText = board }).ClickAsync();
        await Button("Members").ClickAsync();
        await SavingAsync(() => Page.GetByLabel("Remove Carol Dahl").ClickAsync());
        await Expect(Page.Locator(".members li")).ToHaveCountAsync(1);
    }
}
