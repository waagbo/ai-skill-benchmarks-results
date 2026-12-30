using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

/// <summary>Moving cards and lists, with and without a mouse.</summary>
public sealed class MovingTests(AppFixture app) : BrowserTest(app)
{
    [Fact]
    public async Task Cards_can_be_dragged_within_a_list_and_between_lists()
    {
        await NewBoardAsync(("To do", ["a", "b", "c"]), ("Done", ["z"]));

        await Card("c").DragToAsync(Card("a"));
        await ExpectCardsAsync("To do", "c", "a", "b");

        await Card("c").DragToAsync(Card("a"));
        await ExpectCardsAsync("To do", "a", "c", "b");

        await Card("a").DragToAsync(Card("z"));
        await ExpectCardsAsync("To do", "c", "b");
        await ExpectCardsAsync("Done", "a", "z");

        // Onto the list itself: to the end.
        await Card("c").DragToAsync(List("Done").GetByRole(AriaRole.Heading));
        await ExpectCardsAsync("Done", "a", "z", "c");

        await Page.ReloadAsync();
        await ExpectCardsAsync("To do", "b");
        await ExpectCardsAsync("Done", "a", "z", "c");
    }

    [Fact]
    public async Task A_card_dropped_between_two_cards_lands_between_them()
    {
        await NewBoardAsync(("To do", ["a", "b"]), ("Done", ["z"]));
        var above = await Card("a").BoundingBoxAsync();
        var below = await Card("b").BoundingBoxAsync();
        // The middle of the space between the two cards, which is on neither of them.
        var between = (above!.Y + above.Height + below!.Y) / 2;

        var start = await Card("z").BoundingBoxAsync();
        await Card("z").HoverAsync();
        await Page.Mouse.DownAsync();
        // Down first and then sideways, so the pointer does not pass over the card "a" on the way.
        await Page.Mouse.MoveAsync(start!.X + (start.Width / 2), between, new() { Steps = 4 });
        await Page.Mouse.MoveAsync(above.X + (above.Width / 2), between, new() { Steps = 10 });
        await Page.Mouse.MoveAsync(above.X + (above.Width / 2) + 4, between, new() { Steps = 2 });
        await Page.Mouse.UpAsync();

        await ExpectCardsAsync("To do", "a", "z", "b");
    }

    [Fact]
    public async Task The_same_moves_work_with_the_keyboard_alone()
    {
        await NewBoardAsync(("To do", ["a", "b"]), ("Done", ["z"]));

        await PressMoveAsync("a", "Move down");
        await ExpectCardsAsync("To do", "b", "a");
        // The focus stays on the moved card, so the next move needs no searching.
        await Assertions.Expect(IconButton("Move the card a")).ToBeFocusedAsync();

        // The menu of a moved card opens again.
        await PressMoveAsync("a", "Move up");
        await ExpectCardsAsync("To do", "a", "b");

        await PressMoveAsync("a", "Move to Done");
        await ExpectCardsAsync("To do", "b");
        await ExpectCardsAsync("Done", "z", "a");
        await Assertions.Expect(ById("card-dialog")).ToHaveCountAsync(0);

        await Page.ReloadAsync();
        await ExpectCardsAsync("Done", "z", "a");
    }

    [Fact]
    public async Task A_card_can_be_opened_with_the_keyboard()
    {
        await NewBoardAsync(("To do", ["a"]));

        await Card("a").Locator("fluent-button.card-title").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Assertions.Expect(ById("card-dialog")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task Lists_can_be_renamed_and_reordered()
    {
        await NewBoardAsync(("One", []), ("Two", []), ("Three", []));

        await ListMenuAsync("Three", "Move left");
        await ExpectListsAsync("One, Three, Two");
        // Again on the list that just moved: its menu must still open.
        await ListMenuAsync("Three", "Move left");
        await ExpectListsAsync("Three, One, Two");

        await ListMenuAsync("Three", "Rename");
        await TextBox("New name of the list").FillAsync("First");
        await TextBox("New name of the list").PressAsync("Enter");
        await ExpectListsAsync("First, One, Two");

        await Page.ReloadAsync();
        await ExpectListsAsync("First, One, Two");
    }

    private async Task PressMoveAsync(string card, string item)
    {
        await IconButton($"Move the card {card}").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        // The menu takes the focus a moment after it opens. Keys pressed before that are lost.
        await Assertions.Expect(Page.Locator("fluent-menu-item:focus")).ToHaveCountAsync(1);

        var target = MenuItem(item);
        for (var presses = 0; presses < 10 && !await target.EvaluateAsync<bool>("item => item === document.activeElement"); presses++)
        {
            await Page.Keyboard.PressAsync("ArrowDown");
        }

        await Assertions.Expect(target).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
    }

    private async Task ListMenuAsync(string list, string item)
    {
        await IconButton($"Actions for the list {list}").ClickAsync();
        await MenuItem(item).ClickAsync();
    }

    private Task ExpectListsAsync(string names) => Expect.EventuallyAsync(names, async () =>
        string.Join(", ", await ById("list").EvaluateAllAsync<string[]>("lists => lists.map(l => l.dataset.listName)")));
}
