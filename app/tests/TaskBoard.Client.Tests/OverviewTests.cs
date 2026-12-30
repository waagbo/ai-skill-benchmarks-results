using System.Net;
using Bunit;
using TaskBoard.Shared;

namespace TaskBoard.Client.Tests;

public class OverviewTests : ClientTest
{
    private static readonly BoardSummaryDto Garden = new(Guid.NewGuid(), "Garden");

    [Fact]
    public void It_shows_a_spinner_until_the_boards_are_there()
    {
        var release = Api.Hold("GET /api/boards");
        var app = Open();
        app.WaitForElement("fluent-spinner");

        release(HttpStatusCode.OK, new[] { Garden });

        app.WaitForElement(TestId("board-tile"));
        Assert.Empty(app.FindAll("fluent-spinner"));
        Assert.Contains("Garden", Element(app, "board-tile").TextContent);
    }

    [Fact]
    public void Without_boards_it_says_so()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());

        SeesText(Open(), "You have no boards yet.");
    }

    [Fact]
    public void A_failed_load_shows_a_message_and_retry()
    {
        Api.Refuse("GET /api/boards", HttpStatusCode.ServiceUnavailable, "The database cannot be reached.");
        var app = Open();
        SeesText(app, "The database cannot be reached.");

        Api.On("GET /api/boards", new[] { Garden });
        Click(app, "retry");

        app.WaitForElement(TestId("board-tile"));
    }

    [Fact]
    public void When_the_boards_cannot_be_loaded_after_a_create_it_says_so_and_offers_retry()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        Api.On("POST /api/boards", Garden);
        var app = Open();
        Click(app, "board-create");
        Type(app, "board-name-input", "Garden");
        Api.Unreachable("GET /api/boards");

        Submit(app, "board-create-submit");

        SeesText(app, "The server cannot be reached.");
        Api.On("GET /api/boards", new[] { Garden });
        Click(app, "retry");
        app.WaitForElement(TestId("board-tile"));
        app.WaitForAssertion(() => Assert.False(Has(app, "retry")));
    }

    [Fact]
    public void A_tile_opens_its_board_with_the_mouse_and_with_enter()
    {
        Api.On("GET /api/boards", new[] { Garden });
        var app = Open();

        Click(app, "board-tile");
        app.WaitForAssertion(() => Assert.Equal($"boards/{Garden.Id}", Path));

        Navigation.NavigateTo("");
        Element(app, "board-tile").KeyDown("Enter");
        app.WaitForAssertion(() => Assert.Equal($"boards/{Garden.Id}", Path));
    }

    [Fact]
    public void A_new_board_is_created_and_shown()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        Api.On("POST /api/boards", Garden);
        var app = Open();

        Click(app, "board-create");
        Type(app, "board-name-input", "Garden");
        Api.On("GET /api/boards", new[] { Garden });
        Submit(app, "board-create-submit");

        app.WaitForElement(TestId("board-tile"));
        Assert.Equal(new NameRequest("Garden"), Assert.Single(Api.Sent<NameRequest>("POST /api/boards")));
        Assert.False(Has(app, "board-name-input"));
    }

    [Fact]
    public void While_creating_the_form_is_locked_and_a_double_click_creates_one_board()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        Api.Hold("POST /api/boards");
        var app = Open();
        Click(app, "board-create");
        Type(app, "board-name-input", "Garden");

        Submit(app, "board-create-submit");
        Submit(app, "board-create-submit");

        app.WaitForAssertion(() => Assert.True(Element(app, "board-create-submit").HasAttribute("disabled")));
        Assert.True(Element(app, "board-name-input").HasAttribute("readonly"));
        Assert.Equal(1, Api.Count("POST /api/boards"));
    }

    [Fact]
    public void After_the_new_board_form_closes_the_focus_is_on_create_board()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        var app = Open();
        Click(app, "board-create");

        Click(app, "form-cancel");

        HasFocus(app, () => Element(app, "board-create"));
    }

    [Fact]
    public void A_failed_create_shows_a_message_and_keeps_the_name()
    {
        Api.On("GET /api/boards", Array.Empty<BoardSummaryDto>());
        Api.Unreachable("POST /api/boards");
        var app = Open();
        Click(app, "board-create");
        Type(app, "board-name-input", "Garden");

        Submit(app, "board-create-submit");

        SeesText(app, "The server cannot be reached.");
        Assert.Equal("Garden", Value(Element(app, "board-name-input")));
    }
}
