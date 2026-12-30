using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class DragTests : BoardPageTest
{
    private static readonly string Move = $"POST {Sample.Url}/cards/{Sample.Quotes.Id}/move";

    private static IElement Zone(IRenderedComponent<BoardPage> screen, CardDto card) =>
        Card(screen, card).Closest("[data-droppable]")!;

    private static IElement End(IRenderedComponent<BoardPage> screen, string list) =>
        List(screen, list).QuerySelector(".list-end")!;

    private static void Start(IRenderedComponent<BoardPage> screen, CardDto card) =>
        Zone(screen, card).DragStart();

    private static void Drop(IRenderedComponent<BoardPage> screen, IElement target) => target.Drop();

    [Fact]
    public void A_card_dropped_on_another_shows_there_before_the_server_answers()
    {
        var screen = Open();
        var held = Server.Hold(Move);

        Start(screen, Sample.Quotes);
        Drop(screen, Zone(screen, Sample.Blog));

        Assert.Equal(["Collect customer quotes", "Move the blog"], Titles(screen, "In progress"));
        Assert.Equal(["Write the redirect map"], Titles(screen, "Backlog"));
        var sent = Server.BodyOf(Move);
        Assert.Equal(Sample.Doing, sent.GetProperty("listId").GetGuid());
        Assert.Equal(Sample.Blog.Id, sent.GetProperty("overCardId").GetGuid());
        Assert.Equal(0, sent.GetProperty("placement").GetInt32());
        ServerHas(Sample.Board(new ListDto(Sample.Doing, "In progress", [Sample.Quotes, Sample.Blog])));
        held.Answer();
        screen.WaitForAssertion(() => Assert.Single(screen.FindAll(Id("list"))));
    }

    [Fact]
    public void A_card_dropped_below_the_cards_goes_to_the_bottom()
    {
        var screen = Open();
        Server.Hold(Move);

        Start(screen, Sample.Quotes);
        Drop(screen, End(screen, "Done"));

        Assert.Equal(["Set up staging", "Collect customer quotes"], Titles(screen, "Done"));
        Assert.Equal(System.Text.Json.JsonValueKind.Null,
            Server.BodyOf(Move).GetProperty("overCardId").ValueKind);
    }

    [Fact]
    public void A_marker_shows_where_the_card_will_land()
    {
        var screen = Open();
        Start(screen, Sample.Quotes);

        Zone(screen, Sample.Blog).DragOver();

        Assert.NotNull(Zone(screen, Sample.Blog).QuerySelector(".drop-marker + .fluent-card"));
        End(screen, "Done").DragOver();
        Assert.NotNull(End(screen, "Done").QuerySelector(".drop-marker"));
        Assert.Single(screen.FindAll(".drop-marker"));
        Zone(screen, Sample.Quotes).DragEnd();
        Assert.Empty(screen.FindAll(".drop-marker"));
    }

    [Fact]
    public void Moving_down_its_list_the_marker_is_below_the_card_it_is_over()
    {
        var screen = Open();
        Start(screen, Sample.Redirects);

        Zone(screen, Sample.Quotes).DragOver();

        Assert.NotNull(Zone(screen, Sample.Quotes).QuerySelector(".fluent-card + .drop-marker"));
    }

    [Fact]
    public void A_move_that_fails_puts_the_card_back()
    {
        var screen = Open();
        Server.Break(Move);
        Server.Break("GET " + Sample.Url);

        Start(screen, Sample.Quotes);
        Drop(screen, End(screen, "Done"));

        screen.WaitForAssertion(() =>
            Assert.Equal(["Write the redirect map", "Collect customer quotes"], Titles(screen, "Backlog")));
        Assert.Equal(["Set up staging"], Titles(screen, "Done"));
        Assert.Contains("did not answer", screen.Find("[role=alert]").Text());
    }

    [Fact]
    public void A_refused_move_loads_the_board_again_and_says_why()
    {
        var screen = Open();
        Server.Refuse(Move, HttpStatusCode.Conflict, ErrorCodes.CardMoved, "Someone else moved or removed this card.");
        ServerHas(Sample.Board(
            new(Sample.Backlog, "Backlog", [Sample.Redirects]), new(Sample.Done, "Done", [Sample.Staging])));

        Start(screen, Sample.Quotes);
        Drop(screen, End(screen, "Done"));

        screen.WaitForAssertion(() =>
            Assert.Contains("Someone else moved or removed this card.", screen.Find("[role=alert]").Text()));
        Assert.Empty(screen.FindAll("[data-card-title='Collect customer quotes']"));
    }

    [Fact]
    public void Until_a_drag_is_saved_nothing_is_dragged_or_deleted()
    {
        Server.Get($"{Sample.Url}/cards/{Sample.Blog.Id}", new CardDetailDto(
            Sample.Blog.Id, "Move the blog", "", null, Sample.Doing, [], [], [], 0, false));
        var screen = Open();
        Server.Hold(Move);

        Start(screen, Sample.Quotes);
        Drop(screen, End(screen, "Done"));

        Assert.Null(Zone(screen, Sample.Blog).GetAttribute("draggable"));
        Assert.All(screen.FindComponents<FluentMenuItem>().Where(i => i.Markup.Contains("Remove list")),
            item => Assert.True(item.Instance.Disabled));
        screen.Find(".open-members").Click();
        Assert.All(screen.FindAll(".remove-member"), button => Assert.True(button.IsOff()));
        screen.Find(".members-dialog .cancel").Click();
        Card(screen, Sample.Blog).Click();
        screen.WaitForElement(Id("card-dialog-remove"));
        Assert.True(screen.Find(Id("card-dialog-remove")).IsOff());
    }

    [Fact]
    public void A_card_dropped_on_itself_stays()
    {
        var screen = Open();

        Start(screen, Sample.Quotes);
        Drop(screen, Zone(screen, Sample.Quotes));

        Assert.Empty(Server.Changes);
    }
}
