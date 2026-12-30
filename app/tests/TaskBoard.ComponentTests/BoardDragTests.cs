using System.Net;
using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class BoardDragTests : BoardTest
{
    private static AngleSharp.Dom.IElement Slot(IRenderedComponent<BoardPage> screen, string card) =>
        CardElement(screen, card).ParentElement!;

    private string Move(CardDto card) => Sample.Call("POST", $"cards/{card.Id}/move");

    [Fact]
    public void A_card_dragged_to_another_list_shows_there_at_once_and_is_saved()
    {
        var release = Server.Holds(Move(Sample.Blog));
        var screen = Open();

        Slot(screen, "Move the blog").DragStart();
        ListElement(screen, "Done").Drop();

        Assert.Equal("Backlog 2: Design the pricing page, Write the redirect map | Done 1: Move the blog", Picture(screen));
        var sent = Server.Sent<MoveCardRequest>(Move(Sample.Blog));
        Assert.Equal((Sample.Done.Id, (Guid?)null, Sample.Blog.Version), (sent.ListId, sent.BeforeCardId, sent.Version));
        release.SetResult();
    }

    [Fact]
    public void A_card_dragged_down_takes_the_place_of_the_card_it_is_dropped_on()
    {
        Server.Done(Move(Sample.Pricing));
        var screen = Open();

        Slot(screen, "Design the pricing page").DragStart();
        Slot(screen, "Move the blog").Drop();

        Assert.Equal(Sample.Redirects.Id, Server.Sent<MoveCardRequest>(Move(Sample.Pricing)).BeforeCardId);
    }

    [Fact]
    public void With_a_filter_on_a_dropped_card_lands_before_the_card_it_is_dropped_on()
    {
        Server.Done(Move(Sample.Pricing));
        var screen = Open();
        screen.TestId("filter-text").Change("pricing");

        Slot(screen, "Design the pricing page").DragStart();
        Slot(screen, "Write the redirect map").Drop();

        Assert.Equal(Sample.Redirects.Id, Server.Sent<MoveCardRequest>(Move(Sample.Pricing)).BeforeCardId);
    }

    [Fact]
    public void A_drop_that_changes_nothing_sends_nothing()
    {
        var screen = Open();

        Slot(screen, "Write the redirect map").DragStart();
        ListElement(screen, "Backlog").Drop();

        Assert.DoesNotContain(Server.Calls, c => c.StartsWith("POST"));
    }

    [Fact]
    public void A_drag_that_fails_puts_the_card_back_and_can_be_tried_again()
    {
        Server.Unreachable(Move(Sample.Blog));
        var screen = Open();
        Server.Unreachable(Sample.Read);

        Slot(screen, "Move the blog").DragStart();
        ListElement(screen, "Done").Drop();

        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.Equal("Backlog 3: Design the pricing page, Move the blog, Write the redirect map | Done 0:", Picture(screen));
        var first = Server.Sent<MoveCardRequest>(Move(Sample.Blog));
        Server.Done(Move(Sample.Blog));
        Server.Answers(Sample.Read, Sample.Board());

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.DoesNotContain("The server cannot be reached.", screen.Markup));
        Assert.Equal(first, Server.Sent<MoveCardRequest>(Move(Sample.Blog)));
    }

    [Fact]
    public void Dragging_a_changed_card_is_refused_with_a_message_and_reload()
    {
        Server.Refuses(Move(Sample.Blog), HttpStatusCode.Conflict, "card_changed", "Someone else has changed this card.");
        var screen = Open();

        Slot(screen, "Move the blog").DragStart();
        ListElement(screen, "Done").Drop();

        screen.WaitForAssertion(() => Assert.Contains("Someone else has changed this card.", screen.Markup));
        Assert.StartsWith("Backlog 3:", Picture(screen));
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog with { Cards = [Sample.Pricing] }, Sample.Done));
        screen.Button("Reload").Click();
        screen.WaitForAssertion(() => Assert.Equal("Backlog 1: Design the pricing page | Done 0:", Picture(screen)));
        Assert.DoesNotContain("Someone else has changed this card.", screen.Markup);
    }

    [Fact]
    public void A_placeholder_shows_where_the_card_will_go()
    {
        var screen = Open();

        Slot(screen, "Move the blog").DragStart();
        ListElement(screen, "Done").DragEnter();

        Assert.NotNull(ListElement(screen, "Done").QuerySelector(".placeholder"));
        Slot(screen, "Design the pricing page").DragEnter();
        Assert.Null(ListElement(screen, "Done").QuerySelector(".placeholder"));
        Assert.Contains("drop-here", Slot(screen, "Design the pricing page").ClassList);
        Slot(screen, "Move the blog").DragEnd();
        Assert.DoesNotContain("drop-here", Slot(screen, "Design the pricing page").ClassList);
    }

    [Fact]
    public void A_refused_drag_keeps_what_was_loaded_while_it_was_being_saved()
    {
        var release = Server.HoldsRefusal(Move(Sample.Blog), HttpStatusCode.Conflict, "card_changed", "Someone else has changed this card.");
        Server.Done(Sample.Call("POST", $"lists/{Sample.Done.Id}/cards"));
        var screen = Open();
        Slot(screen, "Move the blog").DragStart();
        ListElement(screen, "Done").Drop();
        // Another change loads the board while the move is on its way.
        var added = new CardDto(Guid.NewGuid(), "Ship it", "", null, [], [], [], 0);
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog, Sample.Done with { Cards = [added] }));
        ListElement(screen, "Done").QuerySelector("[data-testid='card-add']")!.Click();
        screen.TestId("card-title-input").Change("Ship it");
        screen.TestId("card-add-submit").Click();
        screen.WaitForAssertion(() => Assert.False(screen.Has("[data-testid='card-title-input']")));

        release.SetResult();

        screen.WaitForAssertion(() => Assert.Contains("Someone else has changed this card.", screen.Markup), TimeSpan.FromSeconds(3));
        Assert.Equal("Backlog 3: Design the pricing page, Move the blog, Write the redirect map | Done 1: Ship it", Picture(screen));
    }
}
