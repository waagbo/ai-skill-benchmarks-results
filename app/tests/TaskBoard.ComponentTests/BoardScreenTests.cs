using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>The board page on the sample board.</summary>
public abstract class BoardPageTest : ClientTest
{
    protected static readonly string Check = $"{Sample.Url}/revision";

    protected void ServerHas(BoardDto board)
    {
        Server.Get(Sample.Url, board);
        Server.Get(Check, new RevisionDto(board.Revision));
    }

    protected IRenderedComponent<BoardPage> Open(BoardDto? board = null)
    {
        ServerHas(board ?? Sample.Default());
        var screen = Render<BoardPage>(p => p.Add(b => b.BoardId, Sample.BoardId));
        screen.WaitForElement(Id("board-title"));
        return screen;
    }

    protected static IElement List(IRenderedComponent<BoardPage> screen, string name) =>
        screen.Find($"[data-testid='list'][data-list-name='{name}']");

    protected static string[] Titles(IRenderedComponent<BoardPage> screen, string list) =>
        [.. List(screen, list).QuerySelectorAll(Id("card")).Select(c => c.GetAttribute("data-card-title")!)];

    protected static IElement Card(IRenderedComponent<BoardPage> screen, CardDto card) =>
        screen.Find($"[data-testid='card'][data-card-title='{card.Title}']");

    protected static string Count(IRenderedComponent<BoardPage> screen, string list) =>
        List(screen, list).QuerySelector(".list-count")!.Text();

    /// <summary>What the browser reports when Escape has closed the dialog.</summary>
    protected static Task EscapeAsync(IRenderedComponent<BoardPage> screen)
    {
        var dialog = screen.Find("fluent-dialog");
        return dialog.TriggerEventAsync("ondialogtoggle", new Microsoft.FluentUI.AspNetCore.Components.DialogToggleEventArgs
        {
            Id = dialog.Id, Type = "toggle", OldState = "open", NewState = "closed",
        });
    }
}

public sealed class BoardScreenTests : BoardPageTest
{
    [Fact]
    public void The_board_shows_its_lists_and_cards_in_order_with_the_number_of_cards()
    {
        var screen = Open();

        Assert.Equal("Website relaunch", screen.Find(Id("board-title")).Text());
        Assert.Equal(["Backlog", "In progress", "Done"],
            screen.FindAll(Id("list")).Select(l => l.GetAttribute("data-list-name")));
        Assert.Equal(["Write the redirect map", "Collect customer quotes"], Titles(screen, "Backlog"));
        Assert.Equal("2", Count(screen, "Backlog"));
        Assert.Equal("1", Count(screen, "Done"));
    }

    [Fact]
    public void A_card_shows_labels_due_date_checklist_progress_and_assignees()
    {
        var screen = Open();

        var card = Card(screen, Sample.Blog);

        Assert.Equal(["Development", "Content"], card.QuerySelectorAll(".label").Select(l => l.Text()));
        Assert.Equal("27 Dec overdue", card.QuerySelector(".due")!.Text());
        Assert.Contains("overdue", card.QuerySelector(".due")!.ClassList);
        Assert.Equal("6 of 9", card.QuerySelector(".progress")!.Text());
        Assert.DoesNotContain("complete", card.QuerySelector(".progress")!.ClassList);
        Assert.Equal(["Alice Berg", "Bob Lind"],
            card.QuerySelectorAll("fluent-avatar").Select(a => a.GetAttribute("aria-label")));
    }

    [Fact]
    public void A_card_due_today_is_not_overdue_and_a_finished_checklist_stands_out()
    {
        var screen = Open();

        var card = Card(screen, Sample.Staging);

        Assert.Equal("28 Dec", card.QuerySelector(".due")!.Text());
        Assert.DoesNotContain("overdue", card.QuerySelector(".due")!.ClassList);
        Assert.Contains("complete", card.QuerySelector(".progress")!.ClassList);
    }

    [Fact]
    public void A_card_without_details_shows_its_title_only()
    {
        var screen = Open();

        var card = Card(screen, Sample.Quotes);

        Assert.Equal("Collect customer quotes", card.Text());
    }

    [Fact]
    public void It_says_that_it_is_loading_and_that_the_board_has_no_lists()
    {
        var held = Server.Hold("GET " + Sample.Url);
        var screen = Render<BoardPage>(p => p.Add(b => b.BoardId, Sample.BoardId));
        Assert.Contains("Loading", screen.Find("[role=status]").Text());

        held.Answer(HttpStatusCode.OK, Sample.Board());

        screen.WaitForAssertion(() => Assert.Contains("no lists yet", screen.Markup));
        Assert.Single(screen.FindAll(Id("list-add")));
    }

    [Fact]
    public void A_load_that_fails_says_so_and_can_be_tried_again()
    {
        Server.Break("GET " + Sample.Url);
        var screen = Render<BoardPage>(p => p.Add(b => b.BoardId, Sample.BoardId));
        Assert.Contains("did not answer", screen.Find("[role=alert]").Text());

        ServerHas(Sample.Default());
        screen.Find(".retry").Click();

        screen.WaitForElement(Id("board-title"));
    }

    [Fact]
    public void A_new_card_is_added_to_its_list()
    {
        var screen = Open();
        var request = $"POST {Sample.Url}/lists/{Sample.Doing}/cards";
        Server.On(request, HttpStatusCode.Created, new CreatedDto(Guid.NewGuid()));
        List(screen, "In progress").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "  Write the tests ");
        ServerHas(Sample.Board(new ListDto(Sample.Doing, "In progress", [Sample.Blog, Sample.Card("Write the tests")])));

        screen.Find("form.name-form").Submit();

        screen.WaitForAssertion(() =>
            Assert.Equal(["Move the blog", "Write the tests"], Titles(screen, "In progress")));
        Assert.Equal("Write the tests", Server.BodyOf(request).GetProperty("title").GetString());
        Assert.Empty(screen.FindAll(Id("card-title-input")));
    }

    [Fact]
    public void A_card_for_a_list_that_was_just_removed_is_refused_and_the_title_stays_readable()
    {
        var screen = Open();
        Server.Refuse($"POST {Sample.Url}/lists/{Sample.Doing}/cards", HttpStatusCode.Conflict,
            ErrorCodes.ListRemoved, "This list was removed.");
        List(screen, "In progress").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Write the tests");
        ServerHas(Sample.Board(new ListDto(Sample.Backlog, "Backlog", [])));

        screen.Find("form.name-form").Submit();

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll(Id("list"))));
        var message = screen.Find("[role=alert]").Text();
        Assert.Contains("This list was removed.", message);
        Assert.Contains("Write the tests", message);
    }

    [Fact]
    public void A_new_list_is_added()
    {
        var screen = Open();
        var request = $"POST {Sample.Url}/lists";
        Server.On(request, HttpStatusCode.Created, new CreatedDto(Guid.NewGuid()));
        screen.Find(Id("list-add")).Click();
        screen.Type(Id("list-name-input"), "Later");
        ServerHas(Sample.Board(new ListDto(Guid.NewGuid(), "Later", [])));

        screen.Find("form.name-form").Submit();

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll("[data-list-name='Later']")));
        Assert.Equal("Later", Server.BodyOf(request).GetProperty("name").GetString());
    }

    [Fact]
    public void A_board_that_is_gone_leads_to_the_overview_with_a_message()
    {
        Server.Refuse("GET " + Sample.Url, HttpStatusCode.NotFound, ErrorCodes.BoardNotFound,
            "This board does not exist or was deleted.");

        Render<BoardPage>(p => p.Add(b => b.BoardId, Sample.BoardId));

        Assert.Equal("http://localhost/", Services.GetRequiredService<NavigationManager>().Uri);
        Server.Get("api/boards", Array.Empty<BoardSummaryDto>());
        Assert.Contains("This board does not exist or was deleted.", Render<Overview>().Find(".notice").Text());
    }

    [Fact]
    public void A_session_that_has_ended_shows_at_the_next_action()
    {
        var screen = Open();
        var ended = false;
        Services.GetRequiredService<Client.Api.SessionState>().Ended += () => ended = true;
        Server.On($"POST {Sample.Url}/lists", HttpStatusCode.Unauthorized);
        screen.Find(Id("list-add")).Click();
        screen.Type(Id("list-name-input"), "Later");

        screen.Find("form.name-form").Submit();

        screen.WaitForAssertion(() => Assert.True(ended));
    }
}
