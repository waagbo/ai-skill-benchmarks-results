using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class ListAndCardTests(AppFixture app)
{
    [Fact]
    public async Task New_lists_go_to_the_right_and_new_cards_to_the_bottom()
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync("Adding");

        await client.AddListAsync(board.Id, "First");
        await client.AddListAsync(board.Id, " Second ");
        var first = (await client.BoardAsync(board.Id)).Lists[0];
        await client.AddCardAsync(board.Id, first.Id, "one");
        await client.AddCardAsync(board.Id, first.Id, " two ");

        var lists = (await client.BoardAsync(board.Id)).Lists;
        Assert.Equal(["First", "Second"], lists.Select(l => l.Name));
        Assert.Equal(["one", "two"], lists[0].Cards.Select(c => c.Title));
    }

    [Fact]
    public async Task Empty_and_overlong_names_are_refused()
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync("Validation");
        var list = await client.AddListAsync(board.Id, new string('a', 100));

        foreach (var name in new[] { " ", new string('a', 101) })
        {
            var response = await client.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new NameRequest(name));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        foreach (var title in new[] { "", new string('a', 201) })
        {
            var response = await client.PostAsJsonAsync($"/api/boards/{board.Id}/lists/{list}/cards", new AddCardRequest(title));
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task Someone_elses_list_cannot_be_reached_through_an_own_board()
    {
        var alice = await app.SignInAsync(AppFixture.Alice);
        var carol = await app.SignInAsync(AppFixture.Carol);
        var board = await alice.SeededBoardAsync();
        var own = await carol.CreateBoardAsync("Carol's");
        var url = $"/lists/{board.Lists[0].Id}/cards";

        var direct = await carol.PostAsJsonAsync($"/api/boards/{board.Id}{url}", new AddCardRequest("intruder"));
        var viaOwnBoard = await carol.PostAsJsonAsync($"/api/boards/{own.Id}{url}", new AddCardRequest("intruder"));
        var newList = await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new NameRequest("intruder"));

        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, viaOwnBoard.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, newList.StatusCode);
    }
}
