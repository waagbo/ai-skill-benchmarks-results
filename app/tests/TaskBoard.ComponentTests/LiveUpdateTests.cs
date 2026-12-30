using System.Net;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client;
using TaskBoard.Client.Api;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

/// <summary>A board that others change while it is open.</summary>
public abstract class LiveTest : CommentTest
{
    /// <summary>Lets time pass until the board has asked the server again.</summary>
    protected void NextCheck()
    {
        var asked = Server.Count("GET " + Check);
        for (var attempt = 0; attempt < 200; attempt++)
        {
            Time.Advance(TimeSpan.FromSeconds(2));
            if (SpinWait.SpinUntil(() => Server.Count("GET " + Check) > asked, 20))
            {
                return;
            }
        }

        Assert.Fail("The board does not ask for changes.");
    }

    /// <summary>Someone else changes the board, and the screen hears of it.</summary>
    protected void Others(BoardDto board, long revision = 1)
    {
        ServerHas(board with { Revision = revision });
        NextCheck();
    }

    protected static BoardDto Changed(string title = "Plan the launch") => Sample.Board(
        new ListDto(Sample.Backlog, "Backlog", [Sample.Redirects, Sample.Quotes, Sample.Card(title)]),
        new ListDto(Sample.Doing, "In progress", [Sample.Blog]),
        new ListDto(Sample.Done, "Done", [Sample.Staging]));

    protected static CardDetailDto TheirVersion => Detail with { Title = "Their title", Version = 8 };

    protected static void Shows(IRenderedComponent<BoardPage> screen, Action assertion) =>
        screen.WaitForAssertion(assertion);
}

public sealed class LiveUpdateTests : LiveTest
{
    [Fact]
    public void The_board_asks_for_the_revision_and_loads_only_when_it_has_risen()
    {
        var screen = Open();
        Time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(0, Server.Count("GET " + Check));

        NextCheck();
        NextCheck();
        Assert.Equal(1, Server.Count("GET " + Sample.Url));
        Others(Changed());

        Shows(screen, () => Assert.Contains("Plan the launch", Titles(screen, "Backlog")));
        Assert.Equal(2, Server.Count("GET " + Sample.Url));
        Assert.True(Server.HeadersOf("GET " + Check).ContainsKey(ApiHeaders.Automatic));
        Assert.True(Server.HeadersOf("GET " + Sample.Url).ContainsKey(ApiHeaders.Automatic));
    }

    [Fact]
    public void Requests_name_whom_the_screen_shows_and_only_those_of_a_person_renew()
    {
        var alice = new UserDto(Sample.Alice.Id, "Alice Berg", "alice@example.test", 0);
        Services.GetRequiredService<SessionState>().User = alice;

        var screen = Open();
        NextCheck();

        Assert.Equal(alice.Id.ToString(), Server.HeadersOf("GET " + Check)[ApiHeaders.User]);
        Assert.False(Server.HeadersOf("GET " + Sample.Url).ContainsKey(ApiHeaders.Automatic));
    }

    [Fact]
    public void The_next_check_waits_for_the_answer_and_one_without_an_answer_is_given_up()
    {
        var screen = Open();
        var held = Server.Hold("GET " + Check);
        NextCheck();

        Time.Advance(TimeSpan.FromSeconds(3));
        Assert.Equal(1, Server.Count("GET " + Check));
        ServerHas(Sample.Default());
        Time.Advance(TimeSpan.FromSeconds(1));
        NextCheck();

        Assert.False(held.Source.Task.IsCompleted);
        Assert.Equal(2, Server.Count("GET " + Check));
    }

    [Fact]
    public void An_update_keeps_an_open_form_its_text_and_the_filter()
    {
        var screen = Open();
        screen.Type(Id("filter-text"), "l");
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Half a title");
        var field = screen.Field(Id("card-title-input"));

        Others(Changed());

        Shows(screen, () => Assert.Contains("Plan the launch", Titles(screen, "Backlog")));
        Assert.Equal("Half a title", screen.Find(Id("card-title-input")).GetAttribute("value"));
        Assert.Same(field, screen.Field(Id("card-title-input")));
        Assert.Equal("l", screen.Find(Id("filter-text")).GetAttribute("value"));
        Assert.DoesNotContain("Collect customer quotes", Titles(screen, "Done"));
    }

    [Fact]
    public void While_the_server_cannot_be_reached_the_board_says_so_and_then_recovers()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Keep me");
        Server.Break("GET " + Check);

        NextCheck();
        Shows(screen, () => Assert.Contains("may be out of date", screen.Find(".out-of-date").Text()));
        Server.Refuse("GET " + Check, HttpStatusCode.ServiceUnavailable, ErrorCodes.Unavailable, "No database.");
        NextCheck();
        Assert.Single(screen.FindAll(".out-of-date"));
        Others(Changed());

        Shows(screen, () => Assert.Empty(screen.FindAll(".out-of-date")));
        Assert.Contains("Plan the launch", Titles(screen, "Backlog"));
        Assert.Equal("Keep me", screen.Find(Id("card-title-input")).GetAttribute("value"));
    }

    [Fact]
    public void An_open_dialog_says_that_it_may_be_out_of_date_too()
    {
        var screen = OpenCard();
        Server.Break("GET " + Check);

        NextCheck();

        Shows(screen, () => Assert.Contains("may be out of date", screen.Find($"fluent-dialog .out-of-date").Text()));
        ServerHas(Sample.Default());
        NextCheck();
        Shows(screen, () => Assert.Empty(screen.FindAll(".out-of-date")));
    }

    [Fact]
    public void A_board_that_is_deleted_or_left_leads_to_the_overview_with_a_message()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Lost with the board");
        Server.Refuse("GET " + Check, HttpStatusCode.NotFound, ErrorCodes.BoardNotFound, "It is gone for you.");
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo($"boards/{Sample.BoardId}");

        NextCheck();

        screen.WaitForAssertion(() => Assert.Equal("http://localhost/", navigation.Uri));
        Assert.False(Services.GetRequiredService<UnsavedInput>().Any);
        Assert.Equal("It is gone for you.", Services.GetRequiredService<Notices>().Take());
    }

    [Fact]
    public void Text_typed_in_a_list_that_is_removed_stays_in_a_message()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Orphaned thought");

        Others(Sample.Board(new ListDto(Sample.Done, "Done", [])));

        Shows(screen, () => Assert.Contains("Orphaned thought", screen.Find(".lost-input").Text()));
        Assert.Contains("Backlog", screen.Find(".lost-input").Text());
        Others(Sample.Board(new ListDto(Sample.Done, "Done", [Sample.Staging])), 2);
        Shows(screen, () => Assert.Single(screen.FindAll(Id("card"))));
        Assert.Single(screen.FindAll(".lost-input"));
        screen.Find(".lost-input .dismiss").Click();
        Assert.Empty(screen.FindAll(".lost-input"));
    }

    [Fact]
    public void A_title_stays_in_a_message_when_its_list_is_gone_and_its_save_got_no_answer()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Half a title");
        var held = Server.Hold($"POST {Sample.Url}/lists/{Sample.Backlog}/cards");
        screen.Find("form.name-form").Submit();
        ServerHas(Sample.Board(new ListDto(Sample.Done, "Done", [])) with { Revision = 1 });

        held.Fail();

        Shows(screen, () => Assert.Contains("Half a title", screen.Find("main [role=alert]").Text()));
        Assert.Contains("did not answer", screen.Find("main [role=alert]").Text());
    }

    [Fact]
    public async Task A_new_name_for_a_list_shows_in_a_rename_form_that_was_not_typed_in()
    {
        var screen = Open();
        var item = screen.FindComponents<FluentMenuItem>().First(i => i.Markup.Contains("Rename list"));
        await screen.InvokeAsync(() => item.Instance.OnClick.InvokeAsync());

        Others(Sample.Board(new ListDto(Sample.Backlog, "Inbox", [])));

        Shows(screen, () => Assert.Equal("Inbox", screen.Find(".rename-list fluent-text-input").GetAttribute("value")));
        Assert.Empty(screen.FindAll(".lost-input"));
    }

    // A form is also sent with Enter, which needs none of the buttons that a viewer no longer has.
    [Fact]
    public void Enter_in_a_field_that_was_kept_for_a_viewer_sends_and_changes_nothing()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "My card");
        Server.Get(CardUrl, Detail);
        Card(screen, Sample.Blog).Click();
        screen.WaitForElement(Id("card-dialog-title"));
        screen.Find(".add-item").Click();
        screen.Type(".new-item fluent-text-input", "My item");
        screen.Find(".add-label").Click();
        screen.Find("[aria-label='Rename label Content']").Click();
        screen.Type(".rename-label fluent-text-input", "My name");
        screen.Type(".new-label fluent-text-input", "My label");
        Others(Sample.Default() with { Role = BoardRole.Viewer });
        Shows(screen, () => Assert.Empty(screen.FindAll(Id("card-dialog-save"))));
        var field = screen.Field(Id("card-title-input"));

        screen.Find("form.name-form").Submit();
        screen.Find("form.new-item").Submit();
        screen.Find("form.new-label").Submit();
        screen.Find("form.rename-label").Submit();

        Assert.Empty(Server.Changes);
        Assert.Equal(["Export", "Import"], screen.FindAll(".checklist .item-text").Select(i => i.Text()));
        Assert.Equal("My item", screen.Find(".new-item fluent-text-input").GetAttribute("value"));
        // A new field would lose the place of the cursor.
        Assert.Same(field, screen.Field(Id("card-title-input")));
    }

    [Fact]
    public void A_new_name_for_a_label_shows_in_a_rename_form_that_was_not_typed_in()
    {
        var module = JSInterop.SetupModule("./js/page.js");
        module.Mode = JSRuntimeMode.Loose;
        var screen = OpenCard();
        screen.Find(".add-label").Click();
        screen.Find("[aria-label='Rename label Content']").Click();

        Others(Sample.Default() with { Labels = [Sample.Content with { Name = "Copy" }, Sample.Development] });

        Shows(screen, () => Assert.Equal("Copy", screen.Find(".rename-label fluent-text-input").GetAttribute("value")));
        Assert.Contains(module.Invocations["syncFields"], call => Equals(call.Arguments[0], ".rename-label"));
        // Nothing was typed, so nothing stands in the way of a save.
        Server.On("PUT " + CardUrl);
        Save(screen);
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
    }

    [Fact]
    public void Someone_made_a_viewer_while_typing_keeps_the_text_and_can_save_it_as_editor_again()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Keep this");
        List(screen, "Done").QuerySelector(Id("card-add"))!.Click();

        Others(Sample.Default() with { Role = BoardRole.Viewer });

        Shows(screen, () => Assert.True(screen.Find(Id("card-title-input")).HasAttribute("readonly")));
        Assert.Equal("Keep this", screen.Find(Id("card-title-input")).GetAttribute("value"));
        Assert.Empty(screen.FindAll(Id("card-add-submit")));
        Assert.Single(screen.FindAll("form.name-form"));
        Others(Sample.Default(), 2);
        Shows(screen, () => Assert.False(screen.Find(Id("card-title-input")).HasAttribute("readonly")));
        Assert.Single(screen.FindAll(Id("card-add-submit")));
    }

    private static readonly string MoveQuotes = $"POST {Sample.Url}/cards/{Sample.Quotes.Id}/move";

    private static AngleSharp.Dom.IElement Zone(IRenderedComponent<BoardPage> screen, CardDto card) =>
        Card(screen, card).Closest("[data-droppable]")!;

    [Fact]
    public void Others_changes_show_while_a_card_is_held_and_it_can_still_be_dropped()
    {
        var screen = Open();
        Server.On(MoveQuotes);
        Zone(screen, Sample.Quotes).DragStart();

        Others(Changed());

        Shows(screen, () => Assert.Contains("Plan the launch", Titles(screen, "Backlog")));
        Zone(screen, Sample.Blog).Drop();
        screen.WaitForAssertion(() => Assert.Equal(
            Sample.Blog.Id, Server.BodyOf(MoveQuotes).GetProperty("overCardId").GetGuid()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_held_card_that_someone_else_moved_or_archived_is_left_as_they_put_it(bool archived)
    {
        var screen = Open();
        Server.Refuse(MoveQuotes, HttpStatusCode.Conflict, ErrorCodes.CardMoved, "Someone else moved or removed it.");
        Zone(screen, Sample.Quotes).DragStart();
        CardDto[] theirs = archived ? [] : [Sample.Quotes with { Placement = 1 }];
        Others(Sample.Default() with
        {
            Lists =
            [
                new ListDto(Sample.Backlog, "Backlog", [Sample.Redirects]),
                new ListDto(Sample.Doing, "In progress", [Sample.Blog]),
                new ListDto(Sample.Done, "Done", [Sample.Staging, .. theirs]),
            ],
        });
        Shows(screen, () => Assert.DoesNotContain("Collect customer quotes", Titles(screen, "Backlog")));

        Zone(screen, Sample.Blog).Drop();

        screen.WaitForAssertion(() => Assert.Contains("Someone else moved or removed it.", screen.Markup));
        // The card as it was picked up, so that the server sees that it has changed since.
        Assert.Equal(Sample.Quotes.Placement, Server.BodyOf(MoveQuotes).GetProperty("placement").GetInt32());
        Assert.Equal(["Move the blog"], Titles(screen, "In progress"));
        Assert.Equal(!archived, Titles(screen, "Done").Contains("Collect customer quotes"));
    }

    [Fact]
    public void The_reload_after_ones_own_change_shows_under_a_held_card_too()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Plan the launch");
        var held = Server.Hold($"POST {Sample.Url}/lists/{Sample.Backlog}/cards");
        screen.Find("form.name-form").Submit();
        AngleSharp.Dom.IElement Dragged() => Card(screen, Sample.Quotes).Closest("[data-droppable]")!;
        Dragged().DragStart();
        ServerHas(Changed() with { Revision = 1 });

        held.Answer(HttpStatusCode.Created, new CreatedDto(Guid.NewGuid()));

        Shows(screen, () => Assert.Contains("Plan the launch", Titles(screen, "Backlog")));
    }

    // An update can take the held card's element off the page, and Blazor then does not hear that the drag ended.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task The_marker_goes_with_a_drag_that_Blazor_does_not_hear_the_end_of(bool pressed)
    {
        var screen = Open();
        Zone(screen, Sample.Quotes).DragStart();
        Zone(screen, Sample.Blog).DragOver();
        Assert.Single(screen.FindAll(".drop-marker"));

        var page = Services.GetRequiredService<PageEvents>();
        await screen.InvokeAsync(pressed ? page.Pressed : page.DragEnded);

        screen.WaitForAssertion(() => Assert.Empty(screen.FindAll(".drop-marker")));
    }

    [Fact]
    public async Task A_tab_that_comes_back_to_the_front_asks_at_once()
    {
        var screen = Open();
        ServerHas(Changed() with { Revision = 1 });

        await screen.InvokeAsync(() => Services.GetRequiredService<PageEvents>().ToFront());

        Shows(screen, () => Assert.Contains("Plan the launch", Titles(screen, "Backlog")));
    }

    [Fact]
    public void A_card_that_was_closed_is_not_read_again()
    {
        var screen = OpenCard();
        Server.On($"POST {CardUrl}/archive");
        ServerHas(Sample.Default() with { Revision = 1 });
        // As in a browser, the answer comes later, so the dialog sees the new board before it closes.
        var reload = Server.Hold("GET " + Sample.Url);
        screen.Find(Id("card-dialog-remove")).Click();
        reload.Answer(HttpStatusCode.OK, Sample.Default() with { Revision = 1 });
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));

        NextCheck();
        NextCheck();

        Assert.Equal(1, Server.Count("GET " + CardUrl));
    }

    [Fact]
    public void An_open_card_without_changes_shows_the_new_version()
    {
        var screen = OpenCard();
        TypeComment(screen, "Still typing");
        Server.Get(CardUrl, TheirVersion with { Checklist = [new(DraftItem, "Export all", false)] });

        Others(Sample.Default());

        Shows(screen, () => Assert.Equal("Their title", Value(screen, "card-dialog-title")));
        Assert.Equal(["Export all"], screen.FindAll(".checklist .item-text").Select(i => i.Text()));
        Assert.Equal("Still typing", CommentText(screen));
        Assert.Empty(screen.FindAll(".reload-card"));
        Server.On("PUT " + CardUrl);
        screen.Type(Id("comment-input"), "");
        Save(screen);
        screen.WaitForAssertion(() => Assert.False(IsOpen(screen)));
        Assert.Equal(8, Server.BodyOf("PUT " + CardUrl).GetProperty("version").GetInt32());
    }

    [Fact]
    public void An_open_card_with_changes_keeps_them_says_so_and_offers_the_new_version()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        Server.Get(CardUrl, TheirVersion with { Comments = [Question] });

        Others(Sample.Default());

        Shows(screen, () => Assert.Contains("Someone else changed this card", Alert(screen)));
        Assert.Equal("My title", Value(screen, "card-dialog-title"));
        Assert.Single(Comments(screen));
        screen.Find(".reload-card").Click();
        screen.WaitForAssertion(() => Assert.Equal("Their title", Value(screen, "card-dialog-title")));
        Assert.Empty(screen.FindAll($"{Id("card-dialog")} .card-footer [role=alert]"));
    }

    [Fact]
    public void Saving_after_someone_elses_change_sends_the_version_that_was_opened()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        Server.Get(CardUrl, TheirVersion);
        Others(Sample.Default());
        Shows(screen, () => Assert.Single(screen.FindAll(".reload-card")));
        Server.Refuse("PUT " + CardUrl, HttpStatusCode.Conflict, ErrorCodes.CardChanged, "This card was changed.");

        Save(screen);

        screen.WaitForAssertion(() => Assert.Contains("This card was changed.", Alert(screen)));
        Assert.Equal(7, Server.BodyOf("PUT " + CardUrl).GetProperty("version").GetInt32());
    }

    [Fact]
    public void Someone_who_takes_their_changes_back_gets_the_new_version()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        Server.Get(CardUrl, TheirVersion);
        Others(Sample.Default());
        Shows(screen, () => Assert.Single(screen.FindAll(".reload-card")));

        screen.Type(Id("card-dialog-title"), "Move the blog");

        screen.WaitForAssertion(() => Assert.Equal("Their title", Value(screen, "card-dialog-title")));
        Assert.Empty(screen.FindAll(".reload-card"));
    }

    [Fact]
    public void Comments_of_others_show_in_a_card_that_has_changes()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        Server.Get(CardUrl, With(Question));

        Others(Sample.Default());

        Shows(screen, () => Assert.Single(Comments(screen)));
        Assert.Equal("My title", Value(screen, "card-dialog-title"));
        Assert.Empty(screen.FindAll(".reload-card"));
    }

    [Fact]
    public void A_typed_comment_stays_when_someone_removes_the_card()
    {
        var screen = OpenCard();
        TypeComment(screen, "Too late");
        Server.Get(CardUrl, Detail with { Version = 8, Archived = true });

        Others(Sample.Default());

        Shows(screen, () => Assert.Empty(screen.FindAll(Id("comment-submit"))));
        Assert.Equal("Too late", CommentText(screen));
        Assert.True(screen.Find(Id("comment-input")).HasAttribute("readonly"));
        Assert.Contains("Someone removed this card", screen.Find(Id("card-dialog")).Text());
    }

    [Fact]
    public void Someone_made_a_viewer_keeps_the_changes_of_an_open_card_and_cannot_save_them()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");

        Others(Sample.Default() with { Role = BoardRole.Viewer });

        Shows(screen, () => Assert.Empty(screen.FindAll(Id("card-dialog-save"))));
        Assert.Equal("My title", Value(screen, "card-dialog-title"));
        Assert.Contains("You are a viewer of this board", screen.Find(Id("card-dialog")).Text());
    }

    [Fact]
    public void The_members_dialog_and_the_archive_update_while_open()
    {
        var screen = Open();
        screen.Find(".open-members").Click();

        Others(Sample.Default() with { Members = [Sample.Alice] });
        Shows(screen, () => Assert.Single(screen.FindAll(".member-list li")));

        screen.Find(".members-dialog .cancel").Click();
        Server.Get($"{Sample.Url}/archive", Array.Empty<ArchivedCardDto>());
        screen.Find(".open-archive").Click();
        screen.WaitForElement(".archive-dialog p");
        Server.Get($"{Sample.Url}/archive", new[] { new ArchivedCardDto(Guid.NewGuid(), "Just removed", "Done") });
        Others(Sample.Default(), 2);

        Shows(screen, () => Assert.Contains("Just removed", screen.Find(".archive-list").Text()));
    }

    [Fact]
    public void An_earlier_message_does_not_hide_that_someone_else_changed_the_card()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "");
        Save(screen);
        Server.Get(CardUrl, TheirVersion);

        Others(Sample.Default());

        Shows(screen, () => Assert.Contains(
            screen.FindAll($"{Id("card-dialog")} [role=alert]"), a => a.Text().Contains("Someone else changed")));
        Assert.Contains(screen.FindAll($"{Id("card-dialog")} [role=alert]"), a => a.Text().Contains("cannot be empty"));
    }

    [Fact]
    public async Task A_reading_that_was_under_way_when_the_card_was_loaded_again_is_dropped()
    {
        var screen = OpenCard();
        screen.Type(Id("card-dialog-title"), "My title");
        Server.Get(CardUrl, TheirVersion);
        Others(Sample.Default());
        Shows(screen, () => Assert.Single(screen.FindAll(".reload-card")));
        var slow = Server.Hold("GET " + CardUrl);
        var reads = Server.Count("GET " + CardUrl);
        Others(Sample.Default(), 2);
        Assert.True(SpinWait.SpinUntil(() => Server.Count("GET " + CardUrl) > reads, 2000));
        Server.Get(CardUrl, TheirVersion with { Title = "Newest", Version = 9 });
        screen.Find(".reload-card").Click();
        screen.WaitForAssertion(() => Assert.Equal("Newest", Value(screen, "card-dialog-title")));

        await screen.InvokeAsync(() => slow.Answer(HttpStatusCode.OK, TheirVersion));
        NextCheck();

        Assert.Equal("Newest", Value(screen, "card-dialog-title"));
        Assert.Empty(screen.FindAll(".reload-card"));
    }

    [Fact]
    public void Cancelling_a_form_that_cannot_save_moves_the_focus_to_nothing_that_is_gone()
    {
        var screen = Open();
        List(screen, "Backlog").QuerySelector(Id("card-add"))!.Click();
        screen.Type(Id("card-title-input"), "Keep this");
        Others(Sample.Default() with { Role = BoardRole.Viewer });
        Shows(screen, () => Assert.True(screen.Find(Id("card-title-input")).HasAttribute("readonly")));
        var before = FocusMoves;
        screen.Find("form.name-form .cancel").Click();

        Others(Sample.Default(), 2);

        Shows(screen, () => Assert.Equal(3, screen.FindAll(Id("card-add")).Count));
        Assert.Equal(before, FocusMoves);
    }

    [Fact]
    public async Task Cancelling_a_rename_as_a_viewer_does_not_focus_the_menu_that_is_gone()
    {
        var screen = Open();
        var item = screen.FindComponents<FluentMenuItem>().First(i => i.Markup.Contains("Rename list"));
        await screen.InvokeAsync(() => item.Instance.OnClick.InvokeAsync());
        screen.Type(".rename-list fluent-text-input", "Half");
        Others(Sample.Default() with { Role = BoardRole.Viewer });
        Shows(screen, () => Assert.True(screen.Find(".rename-list fluent-text-input").HasAttribute("readonly")));
        var before = FocusMoves;

        screen.Find(".rename-list .cancel").Click();

        Assert.Empty(screen.FindAll(".rename-list"));
        Assert.Equal(before, FocusMoves);
    }

    [Fact]
    public async Task The_role_of_someone_who_has_gone_meanwhile_is_not_focused()
    {
        var screen = Open();
        screen.Find(".open-members").Click();
        Server.Refuse($"PUT {Sample.Url}/members/{Sample.Bob.Id}/role", HttpStatusCode.NotFound,
            ErrorCodes.NotFound, "This person is no longer on this board.");
        ServerHas(Sample.Default() with { Members = [Sample.Alice] });
        var role = screen.FindComponents<FluentSelect<BoardRole, BoardRole>>()
            .Single(s => s.Instance.AriaLabel == "Role of Bob Lind").Instance;
        var before = FocusMoves;

        await screen.InvokeAsync(() => role.ValueChanged.InvokeAsync(BoardRole.Viewer));

        screen.WaitForAssertion(() => Assert.Contains("no longer on this board", screen.Find(".members-dialog").Text()));
        Assert.Equal(before, FocusMoves);
    }
}
