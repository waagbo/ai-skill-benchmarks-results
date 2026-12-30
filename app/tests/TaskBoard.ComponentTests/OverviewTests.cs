using System.Net;
using Bunit;
using TaskBoard.Client.Pages;
using TaskBoard.Shared;

namespace TaskBoard.ComponentTests;

public sealed class OverviewTests : ClientTest
{
    private static readonly BoardSummaryDto Website = new(Guid.NewGuid(), "Website relaunch");

    private void Boards(params BoardSummaryDto[] boards) => Server.Get("api/boards", boards);

    private IRenderedComponent<Overview> OpenForm(string name)
    {
        var screen = Render<Overview>();
        screen.Find(Id("board-create")).Click();
        screen.Type(Id("board-name-input"), name);
        return screen;
    }

    [Fact]
    public void Each_board_is_a_tile_that_opens_it()
    {
        Boards(Website);

        var screen = Render<Overview>();

        var tile = screen.Find(Id("board-tile"));
        Assert.Contains("Website relaunch", tile.Text());
        Assert.Equal($"boards/{Website.Id}", tile.GetAttribute("href"));
    }

    [Fact]
    public void It_says_that_it_is_loading_and_that_there_are_no_boards()
    {
        var held = Server.Hold("GET api/boards");
        var screen = Render<Overview>();
        Assert.Contains("Loading", screen.Find("[role=status]").Text());

        held.Answer(HttpStatusCode.OK, Array.Empty<BoardSummaryDto>());

        screen.WaitForAssertion(() => Assert.Contains("no boards yet", screen.Markup));
        Assert.Single(screen.FindAll(Id("board-create")));
    }

    [Fact]
    public void A_load_that_fails_says_so_and_can_be_tried_again()
    {
        Server.Break("GET api/boards");
        var screen = Render<Overview>();
        Assert.Contains("did not answer", screen.Find("[role=alert]").Text());

        Boards(Website);
        screen.Find(".retry").Click();

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll(Id("board-tile"))));
    }

    [Fact]
    public void A_server_that_does_not_answer_in_30_seconds_counts_as_failed()
    {
        Server.Hold("GET api/boards");
        var screen = Render<Overview>();

        Time.Advance(TimeSpan.FromSeconds(29));
        Assert.Empty(screen.FindAll("[role=alert]"));
        Time.Advance(TimeSpan.FromSeconds(1));

        screen.WaitForAssertion(() => Assert.Contains("did not answer", screen.Find("[role=alert]").Text()));
    }

    [Fact]
    public void A_new_board_appears_on_the_overview()
    {
        Boards();
        Server.On("POST api/boards", HttpStatusCode.Created, new CreatedDto(Website.Id));
        var screen = OpenForm("Website relaunch");

        Boards(Website);
        screen.Find("form").Submit();

        screen.WaitForAssertion(() => Assert.Single(screen.FindAll(Id("board-tile"))));
        Assert.Equal("Website relaunch", Server.BodyOf("POST api/boards").GetProperty("name").GetString());
        Assert.Empty(screen.FindAll(Id("board-name-input")));
    }

    // The next tests cover the add form that boards, lists and cards share.

    [Fact]
    public void While_the_form_saves_it_stays_open_and_takes_no_input()
    {
        Boards();
        Server.Hold("POST api/boards");
        var screen = OpenForm("Launch");

        screen.Find("form").Submit();
        screen.Find("form").Submit();

        Assert.True(screen.Find(Id("board-name-input")).IsOff());
        Assert.True(screen.Find(Id("board-create-submit")).IsOff());
        Assert.True(screen.Find(".cancel").IsOff());
        screen.Find("form").KeyDown("Escape");
        Assert.Single(screen.FindAll(Id("board-name-input")));
        Assert.Equal(1, Server.Count("POST api/boards"));
    }

    [Fact]
    public void A_save_that_fails_keeps_the_typed_text_and_loads_the_screen_again()
    {
        Boards();
        Server.Break("POST api/boards");
        var screen = OpenForm("Launch");
        var before = FocusMoves;
        var field = screen.Find(Id("board-name-input")).Id;

        screen.Find("form").Submit();

        screen.WaitForAssertion(() => Assert.Contains("did not answer", screen.Find("[role=alert]").Text()));
        Assert.Equal("Launch", screen.Find(Id("board-name-input")).GetAttribute("value"));
        Assert.False(screen.Find(Id("board-create-submit")).IsOff());
        Assert.Equal(2, Server.Count("GET api/boards"));
        // The field was off during the save, which takes the focus away from it.
        screen.WaitForAssertion(() => AssertFocusMovedTo(screen.Field(Id("board-name-input")).Element, before));
        // In the browser a field that was just off takes no focus yet, so it has to be a new one.
        Assert.NotEqual(field, screen.Find(Id("board-name-input")).Id);
    }

    [Theory]
    [InlineData("   ", "The board name cannot be empty.")]
    [InlineData(
        "12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901",
        "The board name has up to 100 characters.")]
    public void A_name_that_breaks_the_limits_is_explained_and_not_sent(string name, string message)
    {
        Boards();
        var screen = OpenForm(name);

        screen.Find("form").Submit();

        Assert.Contains(message, screen.Find("[role=alert]").Text());
        Assert.Empty(Server.Changes);
    }

    [Theory]
    [InlineData("Escape")]
    [InlineData(null)]
    public void Cancel_and_Escape_close_the_form(string? key)
    {
        Boards();
        var screen = OpenForm("Launch");

        if (key is null)
        {
            screen.Find(".cancel").Click();
        }
        else
        {
            screen.Find("form").KeyDown(key);
        }

        Assert.Empty(screen.FindAll(Id("board-name-input")));
        screen.Find(Id("board-create")).Click();
        Assert.Equal("", screen.Find(Id("board-name-input")).GetAttribute("value") ?? "");
    }
}
