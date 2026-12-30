using System.Net;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class BoardOverviewTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("alice@example.test", "Alice Berg", new[] { "Website relaunch" })]
    [InlineData("bob@example.test", "Bob Lind", new[] { "Website relaunch" })]
    [InlineData("carol@example.test", "Carol Dahl", new string[0])]
    public async Task A_seeded_user_signs_in_and_sees_their_own_boards(string email, string name, string[] boards)
    {
        using var browser = app.NewBrowser();

        await browser.SignInAsync(email);

        Assert.Equal(name, (await browser.ReadAsync<SessionInfo>(ApiRoutes.Session)).Name);
        var listed = await browser.ReadAsync<BoardSummary[]>(ApiRoutes.Boards);
        Assert.Equal(boards, listed.Select(board => board.Name));
    }
}
