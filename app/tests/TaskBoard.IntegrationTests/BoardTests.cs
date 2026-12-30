using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class BoardTests(AppFixture app)
{
    [Fact]
    public async Task The_creator_of_a_board_is_its_owner_and_it_starts_with_no_lists_and_labels()
    {
        using var board = await TestBoard.CreateAsync(app.Server);

        var read = await board.ReadAsync();

        Assert.True(read.IsOwner);
        Assert.Equal("Olga Owner", Assert.Single(read.Members).Name);
        Assert.Empty(read.Lists);
        Assert.Empty(read.Labels);
    }

    [Fact]
    public async Task The_overview_has_the_boards_of_the_user_ordered_by_name()
    {
        using var browser = await app.Server.SignedInAsync(await app.Server.NewUserAsync());
        foreach (var name in new[] { "beta", "Alpha", "Gamma" })
        {
            await (await browser.SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name))).IdAsync();
        }

        var boards = await browser.GetAsync<List<BoardSummaryDto>>("api/boards");

        Assert.Equal(["Alpha", "beta", "Gamma"], boards.Select(b => b.Name));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_board_name_that_breaks_the_limits_is_refused(string name)
    {
        using var browser = await app.Server.SignedInAsync(await app.Server.NewUserAsync());

        var response = await browser.SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.Invalid), await response.RefusalAsync());
        Assert.Empty(await browser.GetAsync<List<BoardSummaryDto>>("api/boards"));
    }
}
