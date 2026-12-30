using System.Net;
using Bunit;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class BoardChangeTests : BoardTest
{
    private static void AddCard(IRenderedComponent<BoardPage> screen, string list, string title)
    {
        ListElement(screen, list).QuerySelector("[data-testid='card-add']")!.Click();
        screen.TestId("card-title-input").Change(title);
        screen.TestId("card-add-submit").Click();
    }

    /// <summary>Chooses an entry of a list's "…" menu.</summary>
    private static void Choose(IRenderedComponent<BoardPage> screen, string list, string entry)
    {
        var element = screen.FindComponents<ListColumn>().Single(l => l.Instance.List.Name == list)
            .FindAll("fluent-menu-item").Single(i => i.TextContent.Trim() == entry);
        element.TriggerEvent("onmenuitemchange", new MenuItemEventArgs { Id = element.Id });
    }

    [Fact]
    public void A_new_list_is_saved_and_shown_and_its_form_closes()
    {
        Server.Done(Sample.Call("POST", "lists"));
        var screen = Open();
        var doing = new ListDto(Guid.NewGuid(), "Doing", []);

        screen.TestId("list-add").Click();
        screen.TestId("list-name-input").Change("Doing");
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog, Sample.Done, doing));
        screen.TestId("list-add-submit").Click();

        screen.WaitForAssertion(() => Assert.EndsWith("Doing 0:", Picture(screen)));
        Assert.Equal("Doing", Server.Sent<CreateListRequest>(Sample.Call("POST", "lists")).Name);
        Assert.False(screen.Has("[data-testid='list-name-input']"));
    }

    [Fact]
    public void A_new_card_is_added_to_its_list_and_the_form_closes()
    {
        var call = Sample.Call("POST", $"lists/{Sample.Done.Id}/cards");
        Server.Done(call);
        var screen = Open();

        AddCard(screen, "Done", "Ship it");

        screen.WaitForAssertion(() => Assert.False(screen.Has("[data-testid='card-title-input']")));
        Assert.Equal("Ship it", Server.Sent<CreateCardRequest>(call).Title);
        Assert.Equal(2, Server.Calls.Count(c => c == Sample.Read));
    }

    [Fact]
    public void Adding_a_card_to_a_removed_list_is_refused_and_keeps_the_input_until_reload()
    {
        Server.Refuses(Sample.Call("POST", $"lists/{Sample.Done.Id}/cards"), HttpStatusCode.Conflict, "list_removed", "Someone removed this list.");
        var screen = Open();
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog));

        AddCard(screen, "Done", "Ship it");

        screen.WaitForAssertion(() => Assert.Contains("Someone removed this list.", screen.Markup));
        Assert.Equal("Ship it", screen.TestId("card-title-input").GetAttribute("value"));
        screen.Button("Reload").Click();
        screen.WaitForAssertion(() => Assert.False(screen.Has("[data-list-name='Done']")));
    }

    [Fact]
    public void A_board_that_is_gone_at_the_next_action_says_board_not_found()
    {
        Server.Refuses(Sample.Call("POST", $"lists/{Sample.Done.Id}/cards"), HttpStatusCode.NotFound, "board_not_found", "Board not found");
        var screen = Open();

        AddCard(screen, "Done", "Ship it");

        screen.WaitForAssertion(() => Assert.Contains("Board not found", screen.Markup));
        Assert.False(screen.Has("[data-testid='list']"));
    }

    [Fact]
    public void Esc_on_a_button_of_a_form_closes_the_form_too()
    {
        var screen = Open();
        screen.TestId("list-add").Click();

        screen.TestId("list-add-submit").KeyDown("Escape");

        Assert.False(screen.Has("[data-testid='list-name-input']"));
        Assert.DoesNotContain(Server.Calls, c => c.StartsWith("POST"));
    }

    [Fact]
    public void Move_left_and_move_right_send_the_new_place()
    {
        var call = Sample.Call("PUT", $"lists/{Sample.Done.Id}/position");
        Server.Done(call);
        var screen = Open();

        Choose(screen, "Done", "Move left");

        screen.WaitForAssertion(() => Assert.Equal(new MoveListRequest(0), Server.Sent<MoveListRequest>(call)));
    }

    [Fact]
    public void A_moved_list_keeps_the_focus_on_its_menu()
    {
        Server.Done(Sample.Call("PUT", $"lists/{Sample.Backlog.Id}/position"));
        var screen = Open();
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Done, Sample.Backlog));

        Choose(screen, "Backlog", "Move right");

        screen.WaitForAssertion(
            () => Assert.Equal($"list-menu-{Sample.Backlog.Id}", JSInterop.Invocations["taskBoard.focus"].LastOrDefault().Arguments?[0]),
            TimeSpan.FromSeconds(3));
    }

    [Fact]
    public void A_failed_change_from_the_menu_says_so_and_can_be_tried_again()
    {
        var call = Sample.Call("PUT", $"lists/{Sample.Backlog.Id}/position");
        Server.Unreachable(call);
        var screen = Open();
        Choose(screen, "Backlog", "Move right");
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Server.Done(call);

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.DoesNotContain("The server cannot be reached.", screen.Markup));
        Assert.Equal(2, Server.Calls.Count(c => c == call));
    }

    [Fact]
    public void Renaming_a_list_sends_the_name_it_replaces_and_a_conflict_offers_reload()
    {
        var call = Sample.Call("PUT", $"lists/{Sample.Done.Id}/name");
        Server.Refuses(call, HttpStatusCode.Conflict, "name_changed", "Someone else has renamed this list.");
        var screen = Open();
        Choose(screen, "Done", "Rename");
        var input = () => screen.Find("[aria-label='List name']");
        Assert.Equal("Done", input().GetAttribute("value"));
        input().Change("Shipped");
        input().KeyDown("Enter");
        screen.WaitForAssertion(() => Assert.Contains("Someone else has renamed this list.", screen.Markup));
        Assert.Equal(new RenameRequest("Shipped", "Done"), Server.Sent<RenameRequest>(call));
        Assert.Equal("Shipped", input().GetAttribute("value"));
        Server.Answers(Sample.Read, Sample.Board(true, Sample.Backlog, Sample.Done with { Name = "Finished" }));

        screen.Button("Reload").Click();

        screen.WaitForAssertion(() => Assert.Equal("Finished", input().GetAttribute("value")));
        Server.Done(call);
        input().Change("Shipped");
        input().KeyDown("Enter");
        screen.WaitForAssertion(() => Assert.Equal(new RenameRequest("Shipped", "Finished"), Server.Sent<RenameRequest>(call)));
    }

    [Fact]
    public void A_list_with_cards_is_not_removed_and_the_screen_says_why()
    {
        var screen = Open();

        // Cards hidden by the filter count too.
        screen.TestId("filter-text").Change("nothing matches this");
        Choose(screen, "Backlog", "Remove list");

        Assert.Contains("Move or remove the cards of this list first.", screen.Markup);
        Assert.DoesNotContain(Server.Calls, c => c.StartsWith("DELETE"));
    }

    [Fact]
    public void An_empty_list_is_removed_after_asking()
    {
        var call = Sample.Call("DELETE", $"lists/{Sample.Done.Id}");
        Server.Done(call);
        var screen = Open();

        Choose(screen, "Done", "Remove list");
        Assert.DoesNotContain(call, Server.Calls);
        screen.Button("Remove list").Click();

        screen.WaitForAssertion(() => Assert.Contains(call, Server.Calls));
    }

    [Fact]
    public void While_a_change_is_saved_delete_buttons_are_off_and_cards_cannot_be_dragged()
    {
        var release = Server.Holds(Sample.Call("PUT", $"lists/{Sample.Done.Id}/position"));
        var screen = Open();

        Choose(screen, "Done", "Move left");

        Assert.All(screen.FindAll("fluent-menu-item").Where(i => i.TextContent.Trim() == "Remove list"), i => Assert.True(i.HasAttribute("disabled")));
        Assert.All(screen.FindAll(".card-slot"), c => Assert.Null(c.GetAttribute("draggable")));
        release.SetResult();
        screen.WaitForAssertion(() => Assert.All(screen.FindAll(".card-slot"), c => Assert.Equal("true", c.GetAttribute("draggable"))));
    }

    [Fact]
    public void Enter_submits_and_Esc_closes_the_form_for_a_new_card()
    {
        var call = Sample.Call("POST", $"lists/{Sample.Done.Id}/cards");
        Server.Done(call);
        var screen = Open();

        ListElement(screen, "Done").QuerySelector("[data-testid='card-add']")!.Click();
        screen.TestId("card-title-input").KeyDown("Escape");
        Assert.False(screen.Has("[data-testid='card-title-input']"));

        ListElement(screen, "Done").QuerySelector("[data-testid='card-add']")!.Click();
        screen.TestId("card-title-input").Change("Ship it");
        screen.TestId("card-title-input").KeyDown("Enter");
        screen.WaitForAssertion(() => Assert.Contains(call, Server.Calls));
    }
}
