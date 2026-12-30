using System.Net;
using Bunit;
using TaskBoard.Client.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class BoardFailureTests : BoardTest
{
    private static void AddCard(IRenderedComponent<BoardPage> screen, string list, string title)
    {
        ListElement(screen, list).QuerySelector("[data-testid='card-add']")!.Click();
        screen.TestId("card-title-input").Change(title);
        screen.TestId("card-add-submit").Click();
    }

    [Fact]
    public void A_saved_change_that_cannot_be_shown_says_so_and_offers_to_try_again()
    {
        var call = Sample.Call("POST", $"lists/{Sample.Done.Id}/cards");
        Server.Done(call);
        var screen = Open();
        Server.Unreachable(Sample.Read);

        AddCard(screen, "Done", "Ship it");

        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        var shipped = Sample.Redirects with { Id = Guid.NewGuid(), Title = "Ship it" };
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog, Sample.Done with { Cards = [shipped] }));
        screen.Button("Try again").Click();
        screen.WaitForAssertion(() => Assert.EndsWith("Done 1: Ship it", Picture(screen)));
        Assert.DoesNotContain("The server cannot be reached.", screen.Markup);
        Assert.Single(Server.Calls, call);
    }

    [Fact]
    public void A_reload_that_fails_says_so_and_can_be_tried_again()
    {
        var move = Sample.Call("POST", $"cards/{Sample.Blog.Id}/move");
        Server.Refuses(move, HttpStatusCode.Conflict, "card_changed", "Someone else has changed this card.");
        var screen = Open();
        CardElement(screen, "Move the blog").ParentElement!.DragStart();
        ListElement(screen, "Done").Drop();
        screen.WaitForAssertion(() => Assert.Contains("Someone else has changed this card.", screen.Markup));
        Server.Unreachable(Sample.Read);

        screen.Button("Reload").Click();

        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Server.Answers(Sample.Read, Sample.Board() with { Name = "Loaded again" });
        screen.Button("Try again").Click();
        screen.WaitForAssertion(() => Assert.Equal("Loaded again", screen.TestId("board-title").TextContent.Trim()));
    }

    [Fact]
    public void A_form_keeps_what_was_typed_when_its_reload_fails()
    {
        Server.Refuses(Sample.Call("POST", $"lists/{Sample.Done.Id}/cards"), HttpStatusCode.Conflict, "list_removed", "Someone removed this list.");
        var screen = Open();
        AddCard(screen, "Done", "Ship it");
        screen.WaitForAssertion(() => Assert.Contains("Someone removed this list.", screen.Markup));
        Server.Unreachable(Sample.Read);

        screen.Button("Reload").Click();

        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.Equal("Ship it", screen.TestId("card-title-input").GetAttribute("value"));
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog));
        screen.Button("Reload").Click();
        screen.WaitForAssertion(() => Assert.False(screen.Has("[data-list-name='Done']")));
    }

    [Fact]
    public void A_dragged_card_opens_only_once_its_move_is_saved()
    {
        var release = Server.Holds(Sample.Call("POST", $"cards/{Sample.Blog.Id}/move"));
        var screen = Open();
        CardElement(screen, "Move the blog").ParentElement!.DragStart();
        ListElement(screen, "Done").Drop();

        // Its version is about to change, so a dialog opened now could not be saved.
        CardElement(screen, "Move the blog").Click();
        Assert.False(screen.Has("[data-testid='card-dialog']"));
        CardElement(screen, "Design the pricing page").Click();
        Assert.True(screen.Has("[data-testid='card-dialog']"));
        release.SetResult();
    }

    [Fact]
    public void A_save_naming_something_that_is_gone_offers_reload()
    {
        Server.Refuses(Sample.Call("PUT", $"cards/{Sample.Pricing.Id}"), HttpStatusCode.NotFound, "not_found", "That is not on this board.");
        var screen = Open();
        CardElement(screen, "Design the pricing page").Click();

        screen.TestId("card-dialog-save").Click();

        screen.WaitForAssertion(() => Assert.NotNull(screen.Button("Reload")));
    }

    [Fact]
    public void A_board_shows_again_after_a_broken_address()
    {
        var screen = Open();
        screen.Render(p => p.Add(x => x.Id, "nonsense"));
        Assert.Contains("Board not found", screen.Markup);

        screen.Render(p => p.Add(x => x.Id, Sample.Id.ToString()));

        screen.WaitForAssertion(() => Assert.Equal("Website relaunch", screen.TestId("board-title").TextContent.Trim()));
    }

    [Fact]
    public void The_focus_returns_to_the_field_after_a_failed_save_and_to_the_button_after_Esc()
    {
        Server.Unreachable(Sample.Call("POST", "lists"));
        var screen = Open();
        screen.TestId("list-add").Click();
        screen.TestId("list-name-input").Change("Doing");
        screen.TestId("list-add-submit").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        // Once when the form opened, and once after the failure: a locked field loses the focus. The field
        // cannot take it back at once, so the script that waits for the next frame gives it.
        screen.WaitForAssertion(() => Assert.Equal(2, JSInterop.Invocations["taskBoard.focusWhenReady"].Count));

        screen.TestId("list-name-input").KeyDown("Escape");

        screen.WaitForAssertion(() => JSInterop.VerifyFocusAsyncInvoke(calledTimes: 1));
    }
}
