using System.Net;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;
using TaskBoard.Domain;

namespace TaskBoard.Api.Tests.Boards;

public sealed class BoardOverviewTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData(Seed.Alice, BoardRole.Owner)]
    [InlineData(Seed.Bob, BoardRole.Member)]
    public async Task A_member_sees_the_board_with_their_role(string email, BoardRole role)
    {
        var session = await app.SignInAsync(email);

        var board = Assert.Single(await session.BoardsAsync(), b => b.Name == Seed.Board);

        Assert.Equal(role, board.Role);
    }

    [Fact]
    public async Task A_user_sees_only_their_own_boards()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var board = await alice.CreateBoardAsync("Alice only");

        Assert.DoesNotContain(await bob.BoardsAsync(), b => b.Id == board.Id);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{board.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await bob.GetAsync($"/api/boards/{Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task A_new_board_is_owned_by_its_creator_and_has_no_lists_and_the_five_labels()
    {
        var carol = await app.SignInAsync(Seed.Carol);

        var board = await carol.CreateBoardAsync("  Summer party  ");

        Assert.Equal("Summer party", board.Name);
        Assert.Equal(BoardRole.Owner, board.Role);
        var member = Assert.Single(board.Members);
        Assert.Equal(("Carol Dahl", BoardRole.Owner), (member.Name, member.Role));
        Assert.Empty(board.Lists);
        Assert.Equal(
            ["Content", "Design", "Development", "Marketing", "Research"],
            board.Labels.Select(l => l.Name));
        Assert.Contains(await carol.BoardsAsync(), b => b.Id == board.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public async Task A_board_needs_a_name_within_the_limit(string? name)
    {
        var alice = await app.SignInAsync(Seed.Alice);

        var response = await alice.PostAsync("/api/boards", new CreateBoardRequest(name));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Signed_out_callers_get_nothing()
    {
        var session = app.NewSession();

        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/boards")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync($"/api/boards/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await session.PostAsync("/api/boards", new CreateBoardRequest("x"))).StatusCode);
    }
}
