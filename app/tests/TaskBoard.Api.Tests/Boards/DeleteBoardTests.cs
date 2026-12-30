using System.Net;
using TaskBoard.Api.Tests.Support;

namespace TaskBoard.Api.Tests.Boards;

public sealed class DeleteBoardTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_deleted_board_leaves_every_members_overview_and_can_no_longer_be_read()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var board = await alice.SeededBoardAsync();

        var response = await alice.DeleteAsync($"/api/boards/{board.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        foreach (var member in new[] { alice, bob })
        {
            Assert.DoesNotContain(await member.BoardsAsync(), b => b.Id == board.Id);
            Assert.Equal(HttpStatusCode.NotFound, (await member.GetAsync($"/api/boards/{board.Id}")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NotFound, (await alice.DeleteAsync($"/api/boards/{board.Id}")).StatusCode);
    }
}

// Its own class, and so its own database: both need the seeded Board, which the test above deletes.
public sealed class DeleteBoardPermissionTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Only_the_owner_can_delete_a_board()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var bob = await app.SignInAsync(Seed.Bob);
        var carol = await app.SignInAsync(Seed.Carol);
        var board = (await bob.BoardsAsync()).Single(b => b.Name == Seed.Board);
        var url = $"/api/boards/{board.Id}";

        Assert.Equal(HttpStatusCode.Forbidden, (await bob.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await app.NewSession().DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await alice.Http.DeleteAsync(url)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await alice.GetAsync(url)).StatusCode);
    }
}
