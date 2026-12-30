using System.Net;
using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class MoveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_move_is_stored_and_a_second_move_from_the_old_list_is_refused()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.SeededBoardAsync();
        var (backlog, done) = (board.Lists[0], board.Lists[^1]);
        var card = backlog.Cards[0];
        var move = new MoveCardRequest(backlog.Id, done.Id, done.Cards[0].Id);

        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/move", move, Ct)).EnsureSuccessStatusCode();
        var stale = await alice.PostAsJsonAsync($"/api/cards/{card.Id}/move", move, Ct);

        var after = await alice.GetFromJsonAsync<BoardDto>($"/api/boards/{board.Id}", Ct);
        Assert.Equal(card.Id, after!.Lists[^1].Cards[0].Id);
        Assert.Equal(card.Version + 1, after.Lists[^1].Cards[0].Version);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        (await alice.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(done.Id, backlog.Id, backlog.Cards[1].Id), Ct)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task A_non_member_cannot_move_a_card()
    {
        using var alice = await app.SignedInAsync(Api.Alice);
        var board = await alice.SeededBoardAsync();
        using var carol = await app.SignedInAsync(Api.Carol);
        var list = board.Lists[0];

        var response = await carol.PostAsJsonAsync($"/api/cards/{list.Cards[0].Id}/move", new MoveCardRequest(list.Id, list.Id, null), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
