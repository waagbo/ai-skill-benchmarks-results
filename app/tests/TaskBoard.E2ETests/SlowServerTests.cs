using Microsoft.Playwright;

namespace TaskBoard.E2ETests;

/// <summary>What happens while the server has not answered yet, or answers with a failure.</summary>
public sealed class SlowServerTests(AppFixture app) : BrowserTest(app)
{
    /// <summary>Holds back the requests that match until the returned source is completed.</summary>
    private async Task<TaskCompletionSource> HoldAsync(string url, string method)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync(url, async route =>
        {
            if (route.Request.Method == method)
            {
                await release.Task;
            }

            await route.ContinueAsync();
        });
        return release;
    }

    [Fact]
    public async Task A_second_card_can_be_dragged_while_the_first_is_still_being_saved()
    {
        await NewBoardAsync(("To do", ["a", "b"]), ("Done", ["z"]));
        var release = await HoldAsync("**/position", "PUT");

        await Card("a").DragToAsync(Card("z"));
        await ExpectCardsAsync("Done", "a", "z");
        await Card("b").HoverAsync();
        await Page.Mouse.DownAsync();
        var target = await List("Done").GetByRole(AriaRole.Heading).BoundingBoxAsync();
        await Page.Mouse.MoveAsync(target!.X + 20, target.Y + 5, new() { Steps = 10 });
        // The first save ends in the middle of the second drag.
        release.SetResult();
        await Task.Delay(1000, TestContext.Current.CancellationToken);
        await Page.Mouse.MoveAsync(target.X + 24, target.Y + 6, new() { Steps = 2 });
        await Page.Mouse.UpAsync();

        await ExpectCardsAsync("Done", "a", "z", "b");
        await Page.ReloadAsync();
        await ExpectCardsAsync("Done", "a", "z", "b");
    }

    [Fact]
    public async Task A_failed_move_stays_reported_after_a_later_move_succeeds()
    {
        await NewBoardAsync(("To do", ["a", "b"]), ("Done", []));
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var moves = 0;
        await Page.RouteAsync("**/position", async route =>
        {
            if (Interlocked.Increment(ref moves) == 1)
            {
                await release.Task;
                await route.FulfillAsync(new() { Status = 409, ContentType = "application/problem+json", Body = """{"detail":"The board has changed. Try the move again."}""" });
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await Card("a").DragToAsync(List("Done").GetByRole(AriaRole.Heading));
        await Card("b").DragToAsync(List("Done").GetByRole(AriaRole.Heading));
        release.SetResult();

        await ExpectCardsAsync("To do", "a");
        await ExpectCardsAsync("Done", "b");
        await Assertions.Expect(Page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("The board has changed. Try the move again.");
    }

    [Fact]
    public async Task Leaving_the_board_while_a_change_is_on_its_way_causes_no_error()
    {
        await NewBoardAsync(("To do", ["a"]), ("Done", []));
        var release = await HoldAsync("**/position", "PUT");
        await Card("a").DragToAsync(List("Done").GetByRole(AriaRole.Heading));

        await Page.Locator("fluent-link.brand").ClickAsync();
        await ById("board-create").WaitForAsync();
        release.SetResult();
        await Task.Delay(1000, TestContext.Current.CancellationToken);

        await Assertions.Expect(Page.Locator("#blazor-error-ui")).ToBeHiddenAsync();
    }

    [Fact]
    public async Task A_dialog_closed_with_Escape_during_a_save_still_shows_the_saved_card()
    {
        await NewBoardAsync(("To do", ["Old"]));
        await OpenCardAsync("Old");
        await Field("card-dialog-title").FillAsync("New");
        var release = await HoldAsync("**/cards/*", "PUT");
        await ById("card-dialog-save").ClickAsync();
        await Assertions.Expect(Button("Cancel")).ToHaveAttributeAsync("disabled", "");

        await Field("card-dialog-title").FocusAsync();
        await Page.Keyboard.PressAsync("Escape");
        release.SetResult();

        await ExpectCardsAsync("To do", "New");
    }
}
