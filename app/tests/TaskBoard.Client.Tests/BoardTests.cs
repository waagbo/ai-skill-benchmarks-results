using System.Net;
using AngleSharp.Dom;
using Bunit;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Shared;
using static TaskBoard.Client.Tests.SampleBoard;

namespace TaskBoard.Client.Tests;

public abstract class BoardScreenTest : ClientTest
{
    protected BoardScreenTest()
    {
        Api.On($"GET {BoardUrl}", Board());
    }

    protected IRenderedComponent<App> OpenBoard()
    {
        var app = Open($"boards/{Id}");
        app.WaitForElement(TestId("board-title"));
        return app;
    }

    protected static IElement CardTile(IRenderedComponent<App> app, string title) =>
        app.Find($"[data-card-title='{title}']");

    protected static IElement List(IRenderedComponent<App> app, string name) => app.Find($"[data-list-name='{name}']");

    protected static List<string> Titles(IRenderedComponent<App> app, string list) =>
        [.. List(app, list).QuerySelectorAll(TestId("card")).Select(c => c.GetAttribute("data-card-title")!)];

    /// <summary>Chooses an entry of a list's menu. The web component reports the choice from JavaScript.</summary>
    protected static async Task Choose(IRenderedComponent<App> app, string list, string testId)
    {
        var column = app.FindComponents<TaskBoard.Client.Boards.ListColumn>().Single(c => c.Instance.List.Name == list);
        var item = column.FindComponents<FluentMenuItem>()
            .Single(i => i.Instance.AdditionalAttributes!["data-testid"].Equals(testId));
        await item.InvokeAsync(() => item.Instance.OnClick.InvokeAsync());
    }

    /// <summary>What FluentSortableList reports after a drag.</summary>
    protected static async Task Drag(IRenderedComponent<App> app, Guid from, int oldIndex, Guid to, int newIndex)
    {
        var target = app.FindComponents<FluentSortableList<CardSummaryDto>>().Single(l => l.Instance.Id == $"list-{to}");
        var args = new FluentSortableListEventArgs(oldIndex, newIndex, $"list-{from}", $"list-{to}");
        await target.InvokeAsync(() => from == to
            ? target.Instance.OnUpdate.InvokeAsync(args)
            : target.Instance.OnAdd.InvokeAsync(args));
    }
}

public class BoardTests : BoardScreenTest
{
    [Fact]
    public void It_shows_lists_with_their_number_of_cards_in_order()
    {
        var app = OpenBoard();

        Assert.Equal("Website relaunch", Element(app, "board-title").TextContent.Trim());
        Assert.Equal(["To do", "Done"], app.FindAll(TestId("list")).Select(l => l.GetAttribute("data-list-name")));
        Assert.Equal("2", List(app, "To do").QuerySelector(".count")!.TextContent);
        Assert.Equal(["Design the pricing page", "Move the blog"], Titles(app, "To do"));
    }

    [Fact]
    public void A_card_shows_labels_due_date_progress_and_assignees()
    {
        var app = OpenBoard();

        var card = CardTile(app, "Design the pricing page");

        Assert.Contains("Design", card.TextContent);
        Assert.Contains("30 Dec", card.TextContent);
        Assert.Contains("3 of 5", card.TextContent);
        Assert.Contains("AB", card.InnerHtml);
        Assert.DoesNotContain("overdue", card.TextContent);
        Assert.Empty(card.QuerySelectorAll(".complete"));
    }

    [Fact]
    public void Overdue_cards_say_so_and_a_completed_checklist_is_marked()
    {
        var app = OpenBoard();

        Assert.Contains("28 Dec overdue", CardTile(app, "Move the blog").QuerySelector(".due.overdue")!.TextContent);
        // Due today is not overdue.
        Assert.Null(CardTile(app, "Set up staging").QuerySelector(".overdue"));
        Assert.Contains("3 of 3", CardTile(app, "Set up staging").QuerySelector(".progress.complete")!.TextContent);
    }

    [Fact]
    public void Overdue_goes_by_the_date_where_the_viewer_is()
    {
        Clock.SetLocalTimeZone(TimeZoneInfo.CreateCustomTimeZone("east", TimeSpan.FromHours(13), "east", "east"));

        var app = OpenBoard();

        Assert.NotNull(CardTile(app, "Set up staging").QuerySelector(".overdue"));
    }

    [Fact]
    public void The_text_filter_hides_cards_and_counts_what_is_shown()
    {
        var app = OpenBoard();

        Type(app, "filter-text", "YEARLY");

        app.WaitForAssertion(() => Assert.Equal(["Design the pricing page"], Titles(app, "To do")));
        Assert.Equal("1", List(app, "To do").QuerySelector(".count")!.TextContent);
        Assert.Equal("0", List(app, "Done").QuerySelector(".count")!.TextContent);
    }

    [Fact]
    public void Selected_labels_show_the_cards_that_have_any_of_them()
    {
        var app = OpenBoard();
        IElement Filter(string name) => app.FindAll(TestId("label-filter")).Single(e => e.TextContent.Trim() == name);

        Filter("Design").Click();
        app.WaitForAssertion(() => Assert.Equal(["Design the pricing page"], Titles(app, "To do")));
        Assert.Equal("true", Filter("Design").GetAttribute("aria-pressed"));

        Filter("Content").Click();
        app.WaitForAssertion(() => Assert.Equal(2, Titles(app, "To do").Count));
        Assert.Empty(Titles(app, "Done"));
    }

    [Fact]
    public void A_board_that_is_not_yours_or_does_not_exist_is_not_found()
    {
        Api.Refuse($"GET {BoardUrl}", HttpStatusCode.NotFound, "Board not found");

        var app = Open($"boards/{Id}");

        SeesText(app, "Board not found");
        Assert.False(Has(app, "board-title"));
    }

    [Fact]
    public void A_failed_load_shows_a_message_and_retry()
    {
        Api.Unreachable($"GET {BoardUrl}");
        var app = Open($"boards/{Id}");
        SeesText(app, "The server cannot be reached.");

        Api.On($"GET {BoardUrl}", Board());
        Click(app, "retry");

        app.WaitForElement(TestId("board-title"));
    }

    [Fact]
    public void A_card_is_added_to_the_list_it_was_typed_in()
    {
        Api.On($"POST {BoardUrl}/lists/{Done}/cards");
        var app = OpenBoard();

        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");
        Submit(app, "card-add-submit");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-title-input")));
        Assert.Equal(new TitleRequest("Ship it"), Assert.Single(Api.Sent<TitleRequest>($"POST {BoardUrl}/lists/{Done}/cards")));
        Assert.Equal(2, Api.Count($"GET {BoardUrl}"));
    }

    [Fact]
    public void While_a_card_is_added_the_form_is_locked_and_nothing_is_sent_twice()
    {
        Api.Hold($"POST {BoardUrl}/lists/{Done}/cards");
        var app = OpenBoard();
        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");

        Submit(app, "card-add-submit");
        Submit(app, "card-add-submit");

        app.WaitForAssertion(() => Assert.True(Element(app, "card-add-submit").HasAttribute("disabled")));
        Assert.True(Element(app, "card-title-input").HasAttribute("readonly"));
        Assert.Equal(1, Api.Count($"POST {BoardUrl}/lists/{Done}/cards"));
    }

    [Fact]
    public void A_card_that_cannot_be_added_stays_typed()
    {
        Api.Refuse($"POST {BoardUrl}/lists/{Done}/cards", HttpStatusCode.ServiceUnavailable, "The database cannot be reached.");
        var app = OpenBoard();
        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");

        Submit(app, "card-add-submit");

        SeesText(app, "The database cannot be reached.");
        Assert.Equal("Ship it", Value(Element(app, "card-title-input")));
    }

    [Fact]
    public void When_the_list_was_removed_meanwhile_the_typed_title_is_still_shown()
    {
        Api.Refuse($"POST {BoardUrl}/lists/{Done}/cards", HttpStatusCode.NotFound, "This list was removed");
        var app = OpenBoard();
        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");
        Api.On($"GET {BoardUrl}", Board() with { Lists = [.. Board().Lists.Take(1)] });

        Submit(app, "card-add-submit");

        SeesText(app, "This list was removed");
        SeesText(app, "Ship it");
    }

    [Fact]
    public async Task A_list_is_added_renamed_moved_and_removed()
    {
        Api.On($"POST {BoardUrl}/lists");
        Api.On($"PUT {BoardUrl}/lists/{Done}");
        Api.On($"POST {BoardUrl}/lists/{Done}/move");
        Api.Refuse($"DELETE {BoardUrl}/lists/{Done}", HttpStatusCode.Conflict, "Only a list without cards can be removed.");
        var app = OpenBoard();

        Click(app, "list-add");
        Type(app, "list-name-input", "Later");
        Submit(app, "list-add-submit");
        app.WaitForAssertion(() => Assert.Equal(1, Api.Count($"POST {BoardUrl}/lists")));

        await Choose(app, "Done", "list-rename");
        Assert.Equal("Done", Value(Element(app, "list-rename-input")));
        Type(app, "list-rename-input", "Shipped");
        Submit(app, "list-rename-submit");
        app.WaitForAssertion(() => Assert.Equal(new NameRequest("Shipped"), Assert.Single(Api.Sent<NameRequest>($"PUT {BoardUrl}/lists/{Done}"))));

        app.WaitForAssertion(() => Assert.False(Has(app, "list-rename-input")));
        await Choose(app, "Done", "list-left");
        app.WaitForAssertion(() => Assert.Equal(new MoveListRequest(-1), Assert.Single(Api.Sent<MoveListRequest>($"POST {BoardUrl}/lists/{Done}/move"))));

        await Choose(app, "Done", "list-remove");
        SeesText(app, "Only a list without cards can be removed.");
    }

    // In a browser, a FluentMenu stops opening once its element has been moved. A moved list builds a new one.
    [Fact]
    public async Task A_list_that_changed_place_builds_its_menu_again()
    {
        Api.On($"POST {BoardUrl}/lists/{Done}/move");
        var app = OpenBoard();
        FluentMenu Menu(string list) => app.FindComponents<TaskBoard.Client.Boards.ListColumn>()
            .Single(c => c.Instance.List.Name == list).FindComponent<FluentMenu>().Instance;
        var before = (Menu("To do"), Menu("Done"));
        Api.On($"GET {BoardUrl}", Board() with { Lists = [.. Board().Lists.AsEnumerable().Reverse()] });

        await Choose(app, "Done", "list-left");

        app.WaitForAssertion(() => Assert.NotSame(before.Item2, Menu("Done")));
        Assert.NotSame(before.Item1, Menu("To do"));
    }

    [Fact]
    public void When_the_board_cannot_be_loaded_after_a_change_it_says_so_and_offers_reload()
    {
        Api.On($"POST {BoardUrl}/lists/{Done}/cards");
        var app = OpenBoard();
        Api.Unreachable($"GET {BoardUrl}");
        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");

        Submit(app, "card-add-submit");

        SeesText(app, "The server cannot be reached.");
        Assert.True(Has(app, "board-title"));
        Api.On($"GET {BoardUrl}", Board() with { Name = "Loaded again" });
        Click(app, "reload");
        app.WaitForAssertion(() => Assert.Equal("Loaded again", Element(app, "board-title").TextContent.Trim()));
    }

    [Fact]
    public void A_restore_that_cannot_be_loaded_again_says_so()
    {
        var card = new ArchivedCardDto(Guid.NewGuid(), "Old idea", "To do", Clock.GetUtcNow());
        Api.On($"GET {BoardUrl}/archive", new[] { card });
        Api.On($"POST {BoardUrl}/cards/{card.Id}/restore");
        var app = OpenBoard();
        Click(app, "archive-open");
        app.WaitForElement(TestId("restore"));
        Api.Unreachable($"GET {BoardUrl}/archive");

        Click(app, "restore");

        SeesText(app, "The server cannot be reached.");
    }

    [Fact]
    public async Task A_drag_shows_at_once_and_is_stored()
    {
        var release = Api.Hold($"POST {BoardUrl}/cards/{Blog}/move");
        var app = OpenBoard();

        var drag = Drag(app, Todo, 1, Done, 0);

        app.WaitForAssertion(() => Assert.Equal(["Move the blog", "Set up staging"], Titles(app, "Done")));
        Assert.Equal(["Design the pricing page"], Titles(app, "To do"));
        Assert.Equal(new MoveCardRequest(Done, Staging, 1), Assert.Single(Api.Sent<MoveCardRequest>($"POST {BoardUrl}/cards/{Blog}/move")));
        release(HttpStatusCode.NoContent, null);
        await drag;
    }

    [Fact]
    public async Task While_a_drag_is_being_saved_delete_buttons_are_off()
    {
        var release = Api.Hold($"POST {BoardUrl}/cards/{Blog}/move");
        var app = OpenBoard();

        var drag = Drag(app, Todo, 1, Done, 0);

        app.WaitForAssertion(() => Assert.True(Element(app, "board-delete").HasAttribute("disabled")));
        Assert.All(app.FindAll(TestId("list-remove")), item => Assert.True(item.HasAttribute("disabled")));
        CardTile(app, "Set up staging").Click();
        Assert.True(Element(app, "card-dialog-cancel").HasAttribute("disabled") is false);
        release(HttpStatusCode.NoContent, null);
        await drag;
        app.WaitForAssertion(() => Assert.False(Element(app, "board-delete").HasAttribute("disabled")));
    }

    [Fact]
    public void An_older_answer_that_arrives_late_does_not_replace_a_newer_board()
    {
        Api.On($"POST {BoardUrl}/lists/{Done}/cards");
        Api.On($"POST {BoardUrl}/lists");
        var app = OpenBoard();
        var older = Api.Hold($"GET {BoardUrl}");
        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");
        Submit(app, "card-add-submit");
        Api.On($"GET {BoardUrl}", Board() with { Name = "Newer" });
        Click(app, "list-add");
        Type(app, "list-name-input", "Later");
        Submit(app, "list-add-submit");
        app.WaitForAssertion(() => Assert.Equal("Newer", Element(app, "board-title").TextContent.Trim()));

        older(HttpStatusCode.OK, Board() with { Name = "Older" });

        app.WaitForAssertion(() => Assert.False(Has(app, "card-title-input")));
        Assert.Equal("Newer", Element(app, "board-title").TextContent.Trim());
    }

    [Fact]
    public void While_a_member_is_added_the_dialog_stays_open()
    {
        Api.Hold($"POST {BoardUrl}/members");
        var app = OpenBoard();
        Click(app, "members");
        Type(app, "member-email", "carol@example.test");

        Submit(app, "member-add");

        app.WaitForAssertion(() => Assert.True(Element(app, "members-close").HasAttribute("disabled")));
        Assert.True(app.FindComponents<FluentDialog>().Single().Instance.PreventDismissOnEscape);
    }

    [Fact]
    public async Task A_drag_that_fails_returns_the_card_and_says_so()
    {
        Api.Unreachable($"POST {BoardUrl}/cards/{Blog}/move");
        var app = OpenBoard();
        Api.Unreachable($"GET {BoardUrl}");

        await Drag(app, Todo, 1, Todo, 0);

        SeesText(app, "The card was not moved.");
        Assert.Equal(["Design the pricing page", "Move the blog"], Titles(app, "To do"));
    }

    [Fact]
    public async Task Of_two_drags_that_both_fail_neither_card_stays_where_it_was_dropped()
    {
        var first = Api.Hold($"POST {BoardUrl}/cards/{Blog}/move");
        var second = Api.Hold($"POST {BoardUrl}/cards/{Pricing}/move");
        var app = OpenBoard();
        Api.Unreachable($"GET {BoardUrl}");
        var one = Drag(app, Todo, 1, Done, 0);
        var two = Drag(app, Todo, 0, Done, 0);

        first(HttpStatusCode.InternalServerError, new ErrorDto("Something went wrong."));
        second(HttpStatusCode.InternalServerError, new ErrorDto("Something went wrong."));
        await Task.WhenAll(one, two);

        app.WaitForAssertion(() => Assert.Equal(["Design the pricing page", "Move the blog"], Titles(app, "To do")));
        Assert.Equal(["Set up staging"], Titles(app, "Done"));
    }

    [Fact]
    public async Task A_board_loaded_while_a_drag_is_being_saved_still_shows_the_drag()
    {
        var release = Api.Hold($"POST {BoardUrl}/cards/{Blog}/move");
        Api.On($"POST {BoardUrl}/lists/{Done}/cards");
        var app = OpenBoard();
        var drag = Drag(app, Todo, 1, Done, 0);

        List(app, "Done").QuerySelector(TestId("card-add"))!.Click();
        Type(app, "card-title-input", "Ship it");
        Submit(app, "card-add-submit");

        app.WaitForAssertion(() => Assert.False(Has(app, "card-title-input")));
        Assert.Equal(["Move the blog", "Set up staging"], Titles(app, "Done"));
        Assert.Equal(["Design the pricing page"], Titles(app, "To do"));
        release(HttpStatusCode.NoContent, null);
        await drag;
    }

    [Fact]
    public async Task A_card_dragged_again_before_its_first_drag_failed_is_not_sent_a_second_time()
    {
        var release = Api.Hold($"POST {BoardUrl}/cards/{Blog}/move");
        var app = OpenBoard();
        var one = Drag(app, Todo, 1, Done, 0);
        var two = Drag(app, Done, 0, Todo, 0);

        release(HttpStatusCode.InternalServerError, new ErrorDto("Something went wrong."));
        await Task.WhenAll(one, two);

        SeesText(app, "The card was not moved. Something went wrong.");
        Assert.Equal(["Design the pricing page", "Move the blog"], Titles(app, "To do"));
        Assert.Equal(1, Api.Count($"POST {BoardUrl}/cards/{Blog}/move"));
    }

    [Fact]
    public async Task A_drag_of_a_card_that_someone_else_moved_is_refused_with_reload()
    {
        Api.Refuse($"POST {BoardUrl}/cards/{Blog}/move", HttpStatusCode.Conflict, "Someone else has moved this card.", ErrorCodes.Stale);
        var app = OpenBoard();

        await Drag(app, Todo, 1, Done, 1);

        SeesText(app, "Someone else has moved this card.");
        Assert.Equal(["Design the pricing page", "Move the blog"], Titles(app, "To do"));
        Assert.Equal(1, Api.Count($"GET {BoardUrl}"));
        Click(app, "reload");
        app.WaitForAssertion(() => Assert.Equal(2, Api.Count($"GET {BoardUrl}")));
    }

    [Fact]
    public async Task A_drag_under_a_filter_lands_before_the_card_it_was_dropped_on()
    {
        Api.On($"POST {BoardUrl}/cards/{Staging}/move");
        var app = OpenBoard();
        Type(app, "filter-text", "o");
        app.WaitForAssertion(() => Assert.Equal(["Move the blog"], Titles(app, "To do")));

        // Dropped at the top of what is shown: before the blog card, below the hidden one above it.
        await Drag(app, Done, 0, Todo, 0);

        Assert.Equal(new MoveCardRequest(Todo, Blog, 1), Assert.Single(Api.Sent<MoveCardRequest>($"POST {BoardUrl}/cards/{Staging}/move")));
    }

    [Fact]
    public void Only_the_owner_sees_delete_and_member_management()
    {
        Api.On($"GET {BoardUrl}", Board(isOwner: false));
        var app = OpenBoard();

        Click(app, "members");

        SeesText(app, "Bob Lind");
        Assert.False(Has(app, "board-delete"));
        Assert.False(Has(app, "member-email"));
        Assert.False(Has(app, "member-remove"));
    }

    [Fact]
    public void Members_are_listed_with_the_owner_marked_and_the_owner_adds_and_removes()
    {
        Api.Refuse($"POST {BoardUrl}/members", HttpStatusCode.NotFound, "No user has this email address.");
        Api.On($"DELETE {BoardUrl}/members/{SampleBoard.Bob.Id}");
        var app = OpenBoard();

        Click(app, "members");
        Assert.Contains("Owner", app.FindAll(TestId("member"))[0].TextContent);
        Assert.DoesNotContain("Owner", app.FindAll(TestId("member"))[1].TextContent);

        Type(app, "member-email", "dan@example.test");
        Submit(app, "member-add");
        SeesText(app, "No user has this email address.");
        Assert.Equal("dan@example.test", Value(Element(app, "member-email")));

        Assert.Single(app.FindAll(TestId("member-remove")));
        Click(app, "member-remove");
        app.WaitForAssertion(() => Assert.Equal(1, Api.Count($"DELETE {BoardUrl}/members/{SampleBoard.Bob.Id}")));
    }

    [Fact]
    public void Deleting_a_board_asks_first_and_then_returns_to_the_overview()
    {
        Api.On($"DELETE {BoardUrl}");
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        var app = OpenBoard();

        Click(app, "board-delete");
        Assert.Equal(0, Api.Count($"DELETE {BoardUrl}"));
        Click(app, "board-delete-confirm");

        app.WaitForAssertion(() => Assert.Equal("", Path));
        Assert.Equal(1, Api.Count($"DELETE {BoardUrl}"));
    }

    // The answer may be lost after the board was deleted, and someone else may have removed you.
    [Fact]
    public void A_delete_that_fails_loads_the_board_again()
    {
        Api.Unreachable($"DELETE {BoardUrl}");
        var app = OpenBoard();
        Click(app, "board-delete");
        Api.Refuse($"GET {BoardUrl}", HttpStatusCode.NotFound, "Board not found");

        Click(app, "board-delete-confirm");

        SeesText(app, "The server cannot be reached.");
        SeesText(app, "Board not found");
    }

    [Fact]
    public void The_archive_lists_removed_cards_and_restores_them()
    {
        var card = new ArchivedCardDto(Guid.NewGuid(), "Old idea", "To do", Clock.GetUtcNow());
        Api.On($"GET {BoardUrl}/archive", new[] { card });
        Api.On($"POST {BoardUrl}/cards/{card.Id}/restore");
        var app = OpenBoard();

        Click(app, "archive-open");
        SeesText(app, "Old idea");
        SeesText(app, "To do");
        Api.On($"GET {BoardUrl}/archive", Array.Empty<ArchivedCardDto>());
        Click(app, "restore");

        SeesText(app, "No archived cards.");
        Assert.Equal(1, Api.Count($"POST {BoardUrl}/cards/{card.Id}/restore"));
    }

    [Fact]
    public void A_restore_without_lists_says_to_add_one()
    {
        var card = new ArchivedCardDto(Guid.NewGuid(), "Old idea", "To do", Clock.GetUtcNow());
        Api.On($"GET {BoardUrl}/archive", new[] { card });
        Api.Refuse($"POST {BoardUrl}/cards/{card.Id}/restore", HttpStatusCode.Conflict, "Add a list first, then restore the card.");
        var app = OpenBoard();

        Click(app, "archive-open");
        Click(app, "restore");

        SeesText(app, "Add a list first");
    }
}
