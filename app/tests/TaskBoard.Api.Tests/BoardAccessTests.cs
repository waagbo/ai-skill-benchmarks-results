using System.Net;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class BoardAccessTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("alice@example.test")]
    [InlineData("bob@example.test")]
    public async Task A_member_reaches_the_board(string email)
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync(email);
        var board = Assert.Single(await browser.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));

        var opened = await browser.ReadAsync<BoardDetails>(ApiRoutes.Board(board.Id));
        Assert.Equal((board.Id, board.Name), (opened.Id, opened.Name));
    }

    [Fact]
    public async Task Someone_elses_board_looks_like_a_board_that_does_not_exist()
    {
        using var alice = app.NewBrowser();
        await alice.SignInAsync("alice@example.test");
        var board = Assert.Single(await alice.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
        using var carol = app.NewBrowser();
        await carol.SignInAsync("carol@example.test");

        var others = await carol.GetAsync(ApiRoutes.Board(board.Id));
        var unknown = await carol.GetAsync(ApiRoutes.Board(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, others.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(
            await unknown.Content.ReadAsStringAsync(Browser.Cancel),
            await others.Content.ReadAsStringAsync(Browser.Cancel));
    }
}
