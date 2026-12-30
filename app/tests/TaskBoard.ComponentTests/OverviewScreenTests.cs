using System.Net;
using Bunit;
using TaskBoard.Client.Layout;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public class OverviewScreenTests : ScreenTest
{
    private const string List = "GET /api/boards";
    private const string Create = "POST /api/boards";
    private static readonly BoardSummary Relaunch = new(Guid.NewGuid(), "Website relaunch");

    private IRenderedComponent<Overview> Overview(List<BoardSummary>? boards = null, List<BoardSummary>? deleted = null)
    {
        Server.Answers(List, new OverviewDto(boards ?? [Relaunch], deleted ?? []));
        var screen = Render<Overview>();
        screen.WaitForAssertion(() => Assert.False(screen.Has(".spinner")));
        return screen;
    }

    private static IRenderedComponent<Overview> OpenForm(IRenderedComponent<Overview> screen, string name)
    {
        screen.TestId("board-create").Click();
        screen.TestId("board-name-input").Change(name);
        return screen;
    }

    [Fact]
    public void A_spinner_shows_while_the_boards_load()
    {
        var release = Server.Holds(List, new OverviewDto([], []));

        var screen = Render<Overview>();

        Assert.True(screen.Has(".spinner"));
        release.SetResult();
        screen.WaitForAssertion(() => Assert.False(screen.Has(".spinner")));
    }

    [Fact]
    public void Each_board_has_a_tile_that_opens_it()
    {
        var screen = Overview();

        var tile = screen.TestId("board-tile");
        Assert.Contains("Website relaunch", tile.TextContent);
        tile.Click();

        Assert.Equal($"/boards/{Relaunch.Id}", Path);
    }

    [Fact]
    public void Without_boards_the_overview_says_so_and_offers_to_create_one()
    {
        var screen = Overview([]);

        Assert.Contains("You have no boards yet.", screen.Markup);
        Assert.NotNull(screen.TestId("board-create"));
    }

    [Fact]
    public void A_new_board_opens_at_once()
    {
        Server.Done(Create);
        var screen = OpenForm(Overview(), "Garden");

        screen.TestId("board-create-submit").Click();

        screen.WaitForAssertion(() => Assert.StartsWith("/boards/", Path));
        var sent = Server.Sent<CreateBoardRequest>(Create);
        Assert.Equal("Garden", sent.Name);
        Assert.Equal($"/boards/{sent.Id}", Path);
    }

    [Fact]
    public void Enter_submits_and_Esc_closes_the_form()
    {
        Server.Done(Create);
        var screen = OpenForm(Overview(), "Garden");

        screen.TestId("board-name-input").KeyDown("Escape");
        Assert.False(screen.Has("[data-testid='board-name-input']"));
        Assert.DoesNotContain(Create, Server.Calls);

        OpenForm(screen, "Garden").TestId("board-name-input").KeyDown("Enter");
        screen.WaitForAssertion(() => Assert.Contains(Create, Server.Calls));
    }

    [Fact]
    public void While_saving_the_form_is_locked()
    {
        var release = Server.Holds(Create);
        var screen = OpenForm(Overview(), "Garden");

        screen.TestId("board-create-submit").Click();
        screen.TestId("board-name-input").KeyDown("Escape");
        screen.TestId("board-name-input").KeyDown("Enter");

        Assert.True(screen.TestId("board-name-input").IsDisabled());
        Assert.True(screen.TestId("board-create-submit").IsDisabled());
        Assert.True(screen.Button("Cancel").IsDisabled());
        Assert.Single(Server.Calls, Create);
        release.SetResult();
    }

    [Fact]
    public void A_failed_save_keeps_the_input_and_trying_again_cannot_add_a_second_board()
    {
        Server.Unreachable(Create);
        var screen = OpenForm(Overview(), "Garden");
        screen.TestId("board-create-submit").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.Equal("Garden", screen.TestId("board-name-input").GetAttribute("value"));
        Assert.False(screen.TestId("board-name-input").IsDisabled());
        var first = Server.Sent<CreateBoardRequest>(Create);
        Server.Done(Create);

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.StartsWith("/boards/", Path));
        Assert.Equal(first.Id, Server.Sent<CreateBoardRequest>(Create).Id);
    }

    [Fact]
    public void A_changed_name_is_sent_as_a_new_board()
    {
        Server.Unreachable(Create);
        var screen = OpenForm(Overview(), "Garden");
        screen.TestId("board-create-submit").Click();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        var first = Server.Sent<CreateBoardRequest>(Create);

        screen.TestId("board-name-input").Change("Kitchen");
        screen.TestId("board-create-submit").Click();

        screen.WaitForAssertion(() => Assert.Equal(2, Server.Calls.Count(c => c == Create)));
        Assert.NotEqual(first.Id, Server.Sent<CreateBoardRequest>(Create).Id);
    }

    [Fact]
    public void An_empty_name_is_not_sent()
    {
        var screen = OpenForm(Overview(), "   ");

        screen.TestId("board-create-submit").Click();

        Assert.Contains("A board name has 1 to 100 characters.", screen.Markup);
        Assert.DoesNotContain(Create, Server.Calls);
        Assert.Equal("100", screen.TestId("board-name-input").GetAttribute("maxlength"));
    }

    [Fact]
    public void Deleted_boards_can_be_restored_and_have_no_tile()
    {
        var gone = new BoardSummary(Guid.NewGuid(), "Old board");
        Server.Done($"POST /api/boards/{gone.Id}/restore");
        var screen = Overview([], [gone]);
        Assert.Contains("Deleted boards", screen.Markup);
        Assert.False(screen.Has("[data-testid='board-tile']"));
        Server.Answers(List, new OverviewDto([gone], []));

        screen.Button("Restore").Click();

        screen.WaitForAssertion(() => Assert.Contains("Old board", screen.TestId("board-tile").TextContent));
        Assert.DoesNotContain("Deleted boards", screen.Markup);
    }

    [Fact]
    public void Boards_that_fail_to_load_can_be_loaded_again()
    {
        Server.Unreachable(List);
        var screen = Render<Overview>();
        screen.WaitForAssertion(() => Assert.Contains("The server cannot be reached.", screen.Markup));
        Assert.DoesNotContain("You have no boards yet.", screen.Markup);
        Server.Answers(List, new OverviewDto([Relaunch], []));

        screen.Button("Try again").Click();

        screen.WaitForAssertion(() => Assert.Contains("Website relaunch", screen.TestId("board-tile").TextContent));
    }

    [Fact]
    public void An_ended_sign_in_leads_to_the_sign_in_page()
    {
        Server.Refuses(List, HttpStatusCode.Unauthorized, "signed_out", "You are signed out.");

        Render<Overview>();

        Assert.Equal("/login", Path);
    }

    [Fact]
    public void The_top_bar_shows_who_is_signed_in_and_signs_them_out()
    {
        Server.Answers("GET /api/auth/me", new UserDto(Guid.NewGuid(), "Alice Berg", "alice@example.test"));
        Server.Done("POST /api/auth/logout");
        var layout = Render<MainLayout>();
        layout.WaitForAssertion(() => Assert.Equal("AB", layout.Find("header [role='img'][aria-label='Alice Berg']").TextContent.Trim()));

        layout.TestId("logout").Click();

        layout.WaitForAssertion(() => Assert.Equal("/login", Path));
    }
}
