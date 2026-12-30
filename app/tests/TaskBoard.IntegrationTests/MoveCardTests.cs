using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class MoveCardTests(AppFixture app)
{
    [Fact]
    public async Task Cards_move_within_and_between_lists()
    {
        var (client, board) = await ArrangeAsync("Moving", "a", "b", "c");
        var (todo, done) = (board.Lists[0], board.Lists[1]);
        var (a, b, c) = (todo.Cards[0], todo.Cards[1], todo.Cards[2]);

        (await client.MoveAsync(board.Id, c, todo.Id, a.Id)).EnsureSuccessStatusCode();
        (await client.MoveAsync(board.Id, a, done.Id, null)).EnsureSuccessStatusCode();
        (await client.MoveAsync(board.Id, b, done.Id, a.Id)).EnsureSuccessStatusCode();

        var after = await client.BoardAsync(board.Id);
        Assert.Equal(["c"], after.Lists[0].Cards.Select(x => x.Title));
        Assert.Equal(["b", "a"], after.Lists[1].Cards.Select(x => x.Title));
    }

    [Fact]
    public async Task A_stale_move_is_refused_and_changes_nothing()
    {
        var (alice, board) = await ArrangeAsync("Conflicting move", "a", "b");
        var card = board.Lists[0].Cards[0];
        (await alice.MoveAsync(board.Id, card, board.Lists[1].Id, null)).EnsureSuccessStatusCode();

        var stale = await alice.MoveAsync(board.Id, card, board.Lists[0].Id, null);

        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("a", (await alice.BoardAsync(board.Id)).Lists[1].Cards.Single().Title);
    }

    [Fact]
    public async Task Shifting_position_because_of_another_card_is_not_a_conflict()
    {
        var (client, board) = await ArrangeAsync("Shifting", "a", "b");
        var (a, b) = (board.Lists[0].Cards[0], board.Lists[0].Cards[1]);
        (await client.MoveAsync(board.Id, a, board.Lists[1].Id, null)).EnsureSuccessStatusCode();

        var response = await client.MoveAsync(board.Id, b, board.Lists[1].Id, null);

        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task A_card_cannot_be_moved_to_another_board()
    {
        var (client, board) = await ArrangeAsync("Source", "a");
        var (_, other) = await ArrangeAsync("Other");

        var response = await client.MoveAsync(board.Id, board.Lists[0].Cards[0], other.Lists[0].Id, null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty((await client.BoardAsync(other.Id)).Lists[0].Cards);
    }

    private async Task<(HttpClient, BoardDto)> ArrangeAsync(string name, params string[] cards)
    {
        var client = await app.SignInAsync(AppFixture.Alice);
        var board = await client.CreateBoardAsync(name);
        var todo = await client.AddListAsync(board.Id, "Todo");
        await client.AddListAsync(board.Id, "Done");
        foreach (var card in cards)
            await client.AddCardAsync(board.Id, todo, card);
        return (client, await client.BoardAsync(board.Id));
    }
}
