using Microsoft.Playwright;
using TaskBoard.Data.Tests;
using static Microsoft.Playwright.Assertions;

namespace TaskBoard.Client.Tests;

public class CardMoveTests(PostgresFixture postgres, BrowserFixture browser) : BrowserTest(postgres, browser)
{
    [Fact]
    public async Task Cards_are_dragged_within_and_between_lists()
    {
        await OpenSeededBoardAsync(Page);

        // To another list, below its cards: to its end.
        await DragAsync(Card(Page, "Write the redirect map"), List(Page, "Done").GetByTestId("card-add"));
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment", "Write the redirect map");

        // Onto a card of another list: in front of it.
        await DragAsync(Card(Page, "Choose an analytics tool"), Card(Page, "Accessibility audit"));
        await ExpectCardsAsync(
            Page, "Review", "Choose an analytics tool", "Accessibility audit", "Contact form with spam filter");

        // Down and up again within a list: into the place of the card that it is dropped on.
        await DragAsync(Card(Page, "Choose an analytics tool"), Card(Page, "Contact form with spam filter"));
        await ExpectCardsAsync(
            Page, "Review", "Accessibility audit", "Contact form with spam filter", "Choose an analytics tool");
        await DragAsync(Card(Page, "Choose an analytics tool"), Card(Page, "Accessibility audit"));
        await ExpectCardsAsync(
            Page, "Review", "Choose an analytics tool", "Accessibility audit", "Contact form with spam filter");

        await Page.ReloadAsync();
        await ExpectCardsAsync(Page, "Backlog", "Collect customer quotes");
        await ExpectCardsAsync(
            Page, "Review", "Choose an analytics tool", "Accessibility audit", "Contact form with spam filter");
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment", "Write the redirect map");
    }

    [Fact]
    public async Task A_drag_on_a_filtered_board_places_the_card_as_the_user_saw_it()
    {
        await OpenSeededBoardAsync(Page);
        await Page.Locator("fluent-toggle-button", new() { HasText = "Development" }).ClickAsync();
        await ExpectCardsAsync(Page, "In progress", "Move the blog to the new CMS");

        await DragAsync(Card(Page, "Set up the staging environment"), Card(Page, "Move the blog to the new CMS"));
        await ExpectCardsAsync(Page, "In progress", "Set up the staging environment", "Move the blog to the new CMS");

        await Page.ReloadAsync();
        await ExpectCardsAsync(
            Page, "In progress",
            "Design the pricing page", "Set up the staging environment", "Move the blog to the new CMS");
    }

    [Fact]
    public async Task Drags_are_not_lost_while_earlier_moves_are_still_being_saved()
    {
        await OpenSeededBoardAsync(Page);
        var saved = new SemaphoreSlim(0);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        Page.Response += (_, response) =>
        {
            if (response.Url.EndsWith("/position") && response.Ok)
            {
                saved.Release();
            }
        };

        await Card(Page, "Write the redirect map").DragToAsync(List(Page, "Done").GetByTestId("card-add"));
        await Card(Page, "Choose an analytics tool").DragToAsync(Card(Page, "Accessibility audit"));

        // A third drag, which is still going on when the earlier moves come back from the server.
        await Card(Page, "Collect customer quotes").HoverAsync();
        await Page.Mouse.DownAsync();
        await Card(Page, "Design the pricing page").HoverAsync();
        release.SetResult();
        for (var move = 0; move < 2; move++)
        {
            Assert.True(await saved.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));
        }

        await Card(Page, "Design the pricing page").HoverAsync();
        await Page.Mouse.UpAsync();
        Assert.True(await saved.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken));

        await Page.ReloadAsync();
        await ExpectCardsAsync(
            Page, "In progress",
            "Collect customer quotes", "Design the pricing page", "Move the blog to the new CMS");
        await ExpectCardsAsync(
            Page, "Review", "Choose an analytics tool", "Accessibility audit", "Contact form with spam filter");
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment", "Write the redirect map");
    }

    [Fact]
    public async Task A_move_of_a_card_that_someone_else_has_moved_is_refused_until_a_reload()
    {
        await OpenSeededBoardAsync(Page);
        var bobs = await NewPageAsync();
        await OpenSeededBoardAsync(bobs, Bob);
        await DragAsync(Card(Page, "Write the redirect map"), List(Page, "Done").GetByTestId("card-add"));

        // Bob's board still has the card in the list that it was in.
        await Card(bobs, "Write the redirect map").DragToAsync(List(bobs, "Review").GetByTestId("card-add"));

        await Expect(bobs.GetByRole(AriaRole.Alert)).ToContainTextAsync("Someone else changed this card");
        await ExpectCardsAsync(
            bobs, "Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");
        await Button(bobs.Locator(".board-page"), "Reload").ClickAsync();
        await ExpectCardsAsync(bobs, "Done", "Set up the staging environment", "Write the redirect map");
        await Expect(bobs.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task A_card_moves_to_another_list_with_the_keyboard_only()
    {
        await OpenSeededBoardAsync(Page);
        var card = Card(Page, "Write the redirect map");
        await TabToAsync(card);
        await Page.Keyboard.PressAsync("Enter");
        var dialog = Page.GetByTestId("card-dialog");
        await Expect(dialog).ToBeFocusedAsync();

        var list = dialog.GetByRole(AriaRole.Combobox);
        await TabToAsync(list);
        // The first arrow key opens the lists at the one that the card is in.
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(list).ToHaveTextAsync("In progress");
        await TabToAsync(dialog.GetByTestId("card-dialog-save"));
        await Page.Keyboard.PressAsync("Enter");

        await Expect(dialog).ToHaveCountAsync(0);
        await ExpectCardsAsync(
            Page, "In progress",
            "Design the pricing page", "Move the blog to the new CMS", "Write the redirect map");
        // The focus is back on the card, in its new list.
        await Expect(card).ToBeFocusedAsync();
    }

    /// <summary>A drag that has reached the server when it returns. The board shows a move before that.</summary>
    private Task DragAsync(ILocator card, ILocator target) => Page.RunAndWaitForResponseAsync(
        () => card.DragToAsync(target), response => response.Url.EndsWith("/position"));

    private async Task TabToAsync(ILocator target)
    {
        for (var presses = 0; presses < 40; presses++)
        {
            await Page.Keyboard.PressAsync("Tab");
            if (await target.EvaluateAsync<bool>("element => element === document.activeElement"))
            {
                return;
            }
        }

        Assert.Fail($"The keyboard does not reach {target}.");
    }

    [Fact]
    public async Task Moves_that_fail_one_after_another_leave_the_board_as_it_was()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.AbortAsync();
        });

        await Card(Page, "Write the redirect map").DragToAsync(List(Page, "Done").GetByTestId("card-add"));
        await Card(Page, "Choose an analytics tool").DragToAsync(Card(Page, "Accessibility audit"));
        release.SetResult();

        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Could not reach the server");
        await ExpectCardsAsync(
            Page, "Backlog", "Write the redirect map", "Choose an analytics tool", "Collect customer quotes");
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment");
    }

    [Fact]
    public async Task A_move_that_fails_goes_back_to_the_board_as_it_was_just_before()
    {
        await OpenSeededBoardAsync(Page);
        await DragAsync(Card(Page, "Write the redirect map"), List(Page, "Done").GetByTestId("card-add"));
        var release = new TaskCompletionSource();
        foreach (var pattern in new[] { "**/position", "**/lists" })
        {
            await Page.RouteAsync(pattern, async route =>
            {
                await release.Task;
                await route.AbortAsync();
            });
        }

        // The move waits behind another change, and both fail.
        await Page.GetByTestId("list-add").ClickAsync();
        await Page.GetByTestId("list-name-input").Locator("input").FillAsync("Later");
        await Page.GetByTestId("list-add-submit").ClickAsync();
        await Card(Page, "Choose an analytics tool").DragToAsync(Card(Page, "Accessibility audit"));
        release.SetResult();

        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Could not reach the server");
        await ExpectCardsAsync(Page, "Backlog", "Choose an analytics tool", "Collect customer quotes");
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment", "Write the redirect map");
    }

    [Fact]
    public async Task A_move_that_fails_leaves_the_move_before_it_in_place()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        // The board that is loaded after the first move takes its time.
        await Page.RouteAsync("**/api/boards/*", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await DragAsync(Card(Page, "Write the redirect map"), List(Page, "Done").GetByTestId("card-add"));

        await Page.RouteAsync("**/position", route => route.AbortAsync());
        await Card(Page, "Choose an analytics tool").DragToAsync(Card(Page, "Accessibility audit"));
        release.SetResult();

        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Could not reach the server");
        await ExpectCardsAsync(Page, "Backlog", "Choose an analytics tool", "Collect customer quotes");
        await ExpectCardsAsync(Page, "Done", "Set up the staging environment", "Write the redirect map");
    }

    [Fact]
    public async Task The_message_of_a_move_that_fails_behind_a_dialog_is_there_when_it_closes()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.AbortAsync();
        });
        await Card(Page, "Write the redirect map").DragToAsync(List(Page, "Done").GetByTestId("card-add"));
        await Page.Locator("#members-button").ClickAsync();
        var dialog = Page.Locator("fluent-dialog");
        await Expect(dialog.Locator(".member-list li")).ToHaveCountAsync(2);
        var failed = new TaskCompletionSource();
        Page.RequestFailed += (_, _) => failed.TrySetResult();
        release.SetResult();
        await failed.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        await Page.WaitForTimeoutAsync(500);

        await dialog.GetByLabel("Close").ClickAsync();

        await Expect(dialog).ToHaveCountAsync(0);
        await Page.WaitForTimeoutAsync(500);
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Could not reach the server");
    }

    [Fact]
    public async Task The_placeholder_shows_where_the_card_goes_on_a_filtered_board()
    {
        await OpenSeededBoardAsync(Page);
        var backlog = List(Page, "Backlog");
        foreach (var title in new[] { "Reply to legal", "Hidden", "Rest" })
        {
            await backlog.GetByTestId("card-add").ClickAsync();
            await backlog.GetByTestId("card-title-input").Locator("input").FillAsync(title);
            await backlog.GetByTestId("card-add-submit").ClickAsync();
            await Expect(Card(Page, title)).ToBeVisibleAsync();
        }

        await Page.GetByTestId("filter-text").Locator("input").FillAsync("re");
        await ExpectCardsAsync(Page, "Backlog", "Write the redirect map", "Reply to legal", "Rest");

        await Card(Page, "Write the redirect map").HoverAsync();
        await Page.Mouse.DownAsync();
        await Card(Page, "Reply to legal").HoverAsync();
        await Card(Page, "Reply to legal").HoverAsync();

        // Behind the card that it is dragged onto, and so in front of the next one that shows.
        await Expect(backlog.Locator(".card-zone:has(.drop-placeholder) .card-title")).ToHaveTextAsync("Rest");
        await Page.Mouse.UpAsync();
    }

    [Fact]
    public async Task A_card_that_was_clicked_does_not_open_over_another_page()
    {
        await OpenSeededBoardAsync(Page);
        var release = new TaskCompletionSource();
        await Page.RouteAsync("**/position", async route =>
        {
            await release.Task;
            await route.ContinueAsync();
        });
        await Card(Page, "Write the redirect map").DragToAsync(List(Page, "Done").GetByTestId("card-add"));

        // The dialog waits for the move, and the user does not.
        await Card(Page, "Accessibility audit").ClickAsync();
        await Page.Locator(".brand").ClickAsync();
        await Expect(Page.GetByTestId("board-create")).ToBeVisibleAsync();
        await Page.RunAndWaitForResponseAsync(
            () =>
            {
                release.SetResult();
                return Task.CompletedTask;
            },
            response => response.Url.EndsWith("/position"));

        await Page.WaitForTimeoutAsync(1000);
        await Expect(Page.GetByTestId("card-dialog")).ToHaveCountAsync(0);
    }
}
