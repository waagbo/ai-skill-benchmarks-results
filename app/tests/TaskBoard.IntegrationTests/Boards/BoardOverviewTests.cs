using TaskBoard.Contracts.Boards;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Boards;

public class BoardOverviewTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(SeedUsers.Alice)]
    [InlineData(SeedUsers.Bob)]
    public async Task Owner_and_member_see_the_board(string email)
    {
        using var user = await app.SignedInAsync(email);

        var boards = await user.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards);

        Assert.Equal("Website relaunch", Assert.Single(boards!).Name);
    }

    [Fact]
    public async Task A_user_who_belongs_to_no_board_sees_none()
    {
        using var carol = await app.SignedInAsync(SeedUsers.Carol);

        var boards = await carol.GetJsonAsync<BoardSummary[]>(ApiRoutes.Boards);

        Assert.Empty(boards!);
    }
}
