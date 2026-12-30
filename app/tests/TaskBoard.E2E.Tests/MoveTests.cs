using static Microsoft.Playwright.Assertions;

namespace TaskBoard.E2E.Tests;

public class MoveTests(AppFixture app) : BrowserTest(app)
{
    private async Task BoardWithCards()
    {
        await NewBoard("To do", "Doing", "Done");
        await AddCards("To do", "a", "b", "c");
    }

    [Fact]
    public async Task Cards_are_dragged_within_and_between_lists()
    {
        await BoardWithCards();

        await Card("a").DragToAsync(List("Done"));
        await ExpectCards("Done", "a");

        await Card("b").DragToAsync(Card("a"));
        await ExpectCards("Done", "b", "a");

        await Card("b").DragToAsync(Card("a"));
        await ExpectCards("Done", "a", "b");

        await Card("b").DragToAsync(Card("a"));
        await ExpectCards("Done", "b", "a");

        await Page.ReloadAsync();
        await ExpectCards("To do", "c");
        await ExpectCards("Done", "b", "a");
    }

    [Fact]
    public async Task Cards_are_moved_with_the_keyboard_alone()
    {
        await BoardWithCards();

        await ChooseFromMenu("c", "Move up");
        await ExpectCards("To do", "a", "c", "b");

        // The menu of a card that has moved still works.
        await ChooseFromMenu("c", "Move up");
        await ExpectCards("To do", "c", "a", "b");

        await ChooseFromMenu("c", "Move to Doing");
        await ExpectCards("Doing", "c");
        await ExpectCards("To do", "a", "b");

        await Page.ReloadAsync();
        await ExpectCards("Doing", "c");
    }

    [Fact]
    public async Task The_card_menu_still_works_after_a_drag()
    {
        await BoardWithCards();

        await Card("c").DragToAsync(Card("a"));
        await ExpectCards("To do", "c", "a", "b");

        await ChooseFromMenu("a", "Move down");
        await ExpectCards("To do", "c", "b", "a");
    }

    [Fact]
    public async Task The_dialog_moves_a_card_to_another_list()
    {
        await BoardWithCards();

        await OpenCard("a");
        await Page.GetByTestId("card-dialog-list").ClickAsync();
        await Page.Locator("fluent-option", new() { HasTextString = "Doing" }).ClickAsync();
        await SaveCard();

        await ExpectCards("Doing", "a");
        await ExpectCards("To do", "b", "c");
    }

    /// <summary>Opens the move menu of a card and picks an entry, without the mouse.</summary>
    private async Task ChooseFromMenu(string card, string entry)
    {
        var menu = IconButton($"Move {card}");
        await menu.FocusAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(MenuItem(entry)).ToBeVisibleAsync();
        // The menu takes the focus a moment after it shows. Keys pressed before that miss it.
        var focused = Page.Locator("fluent-menu-item:focus");
        await Expect(focused).ToHaveCountAsync(1);
        for (var step = 0; step < 10; step++)
        {
            if (await focused.CountAsync() == 1 && (await focused.InnerTextAsync()).Trim() == entry)
            {
                await Page.Keyboard.PressAsync("Enter");
                return;
            }

            await Page.Keyboard.PressAsync("ArrowDown");
        }

        Assert.Fail($"The arrow keys never reached '{entry}'.");
    }
}
