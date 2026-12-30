using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class MoveTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_card_is_moved_within_and_between_lists_and_the_order_is_stored()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo", "Done");
        var a = await app.AddCardAsync(client, lists[0], "a");
        var b = await app.AddCardAsync(client, lists[0], "b");
        var c = await app.AddCardAsync(client, lists[0], "c");
        var x = await app.AddCardAsync(client, lists[1], "x");

        var up = await MoveAsync(client, c, lists[0], before: a.Id);
        var across = await MoveAsync(client, b, lists[1], before: x.Id);
        var last = await MoveAsync(client, a, lists[1], before: null);

        Assert.All([up, across, last], r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        var after = await BoardAsync(client, board);
        Assert.Equal(["c"], after.Lists[0].Cards.Select(card => card.Title));
        Assert.Equal(["b", "x", "a"], after.Lists[1].Cards.Select(card => card.Title));
    }

    [Fact]
    public async Task A_drag_from_an_old_version_changes_nothing()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo", "Done");
        var card = await app.AddCardAsync(client, lists[0], "a");
        await MoveAsync(client, card, lists[1], before: null);

        // Sent with the version from before the first move: any change counts, moving included.
        var response = await MoveAsync(client, card, lists[0], before: null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var after = await BoardAsync(client, board);
        Assert.Empty(after.Lists[0].Cards);
        Assert.Single(after.Lists[1].Cards);
    }

    // Otherwise the card would land somewhere else than where it was dropped, with nothing to say so.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_drop_in_front_of_a_card_that_has_left_the_list_changes_nothing(bool archived)
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo", "Done");
        var x = await app.AddCardAsync(client, lists[0], "x");
        var y = await app.AddCardAsync(client, lists[0], "y");
        await app.AddCardAsync(client, lists[0], "z");

        // Someone else takes y away, while this client still shows it.
        var taken = archived
            ? await client.PostAsJsonAsync($"/api/cards/{y.Id}/archive", new CardVersionRequest(y.Version), Ct)
            : await MoveAsync(client, y, lists[1], before: null);
        var response = await MoveAsync(client, x, lists[0], before: y.Id);

        Assert.Equal(HttpStatusCode.NoContent, taken.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var cards = (await BoardAsync(client, board)).Lists[0].Cards;
        Assert.Equal(["x", "z"], cards.Select(card => card.Title));
        Assert.Equal(x.Version, cards[0].Version);
    }

    [Fact]
    public async Task Moving_a_card_leaves_the_versions_of_the_others_alone()
    {
        using var client = await app.SignInAsync("bob@example.test");
        var (board, lists) = await app.CreateBoardWithListsAsync(client, "Todo");
        var a = await app.AddCardAsync(client, lists[0], "a");
        var b = await app.AddCardAsync(client, lists[0], "b");

        await MoveAsync(client, b, lists[0], before: a.Id);

        var versions = (await BoardAsync(client, board)).Lists[0].Cards.ToDictionary(c => c.Title, c => c.Version);
        Assert.Equal(a.Version, versions["a"]);
        Assert.Equal(b.Version + 1, versions["b"]);
    }

    [Fact]
    public async Task A_move_is_checked_like_any_other_change()
    {
        using var bob = await app.SignInAsync("bob@example.test");
        using var carol = await app.SignInAsync("carol@example.test");
        var (_, lists) = await app.CreateBoardWithListsAsync(bob, "Todo");
        var (_, otherLists) = await app.CreateBoardWithListsAsync(bob, "Elsewhere");
        var card = await app.AddCardAsync(bob, lists[0], "a");

        var stranger = await MoveAsync(carol, card, lists[0], before: null);
        var foreign = await MoveAsync(bob, card, otherLists[0], before: null);

        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, foreign.StatusCode);
    }

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, CardDto card, Guid list, Guid? before) =>
        client.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(list, before, card.Version), Ct);

    private static async Task<BoardDetail> BoardAsync(HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{boardId}", Ct))!;
}
