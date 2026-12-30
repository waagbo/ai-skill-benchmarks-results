using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class MoveCardTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static Task<HttpResponseMessage> MoveAsync(
        HttpClient client, BoardDto board, CardDto card, Guid listId, int index, int? version = null) =>
        client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(listId, index, version ?? card.Version), Ct);

    [Fact]
    public async Task Moving_within_a_list_changes_the_order_and_only_the_moved_cards_version()
    {
        await using var app = NewApp();
        var bob = await app.SignInAsync("bob@example.test");
        var board = await bob.SeededBoardAsync();
        var card = board.Card("Collect customer quotes");

        var response = await MoveAsync(bob, board, card, card.ListId, 0);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, (await response.Content.ReadFromJsonAsync<CardDto>(Ct))!.Version);
        var after = await bob.BoardAsync(board.Id);
        Assert.Equal(["Collect customer quotes", "Write the redirect map", "Choose an analytics tool"], after.Titles("Backlog"));
        Assert.Equal([2, 1, 1], after.List("Backlog").Cards.Select(c => c.Version));
    }

    [Theory]
    [InlineData(1, new[] { "Accessibility audit", "Write the redirect map", "Contact form with spam filter" })]
    [InlineData(99, new[] { "Accessibility audit", "Contact form with spam filter", "Write the redirect map" })]
    [InlineData(-1, new[] { "Write the redirect map", "Accessibility audit", "Contact form with spam filter" })]
    public async Task Moving_to_another_list_puts_the_card_at_the_place_asked_for(int index, string[] expected)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");

        await MoveAsync(alice, board, card, board.List("Review").Id, index);

        var after = await alice.BoardAsync(board.Id);
        Assert.Equal(expected, after.Titles("Review"));
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], after.Titles("Backlog"));
    }

    [Fact]
    public async Task Moving_a_card_someone_else_changed_writes_nothing()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var bob = await app.SignInAsync("bob@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");
        await MoveAsync(bob, board, card, board.List("Done").Id, 0);

        var response = await MoveAsync(alice, board, card, board.List("Review").Id, 0);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(CardMessages.ChangedByOther, await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(board.List("Done").Id, (await alice.BoardAsync(board.Id)).Card(card.Title).ListId);
    }

    [Fact]
    public async Task Moving_an_archived_card_says_it_was_archived()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");
        await app.QueryAsync(db => db.Cards.Where(c => c.Id == card.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(c => c.ArchivedAt, DateTimeOffset.UtcNow), Ct));

        var response = await MoveAsync(alice, board, card, board.List("Done").Id, 0);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(CardMessages.Archived, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Moving_a_card_to_where_it_already_is_is_not_a_change()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Choose an analytics tool");

        var response = await MoveAsync(alice, board, card, card.ListId, 1);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, (await alice.BoardAsync(board.Id)).Card(card.Title).Version);
    }

    [Fact]
    public async Task Cards_cannot_be_moved_by_outsiders_or_between_boards()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var carol = await app.SignInAsync("carol@example.test");
        var board = await alice.SeededBoardAsync();
        var card = board.Card("Write the redirect map");
        var own = await (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Hers"), Ct))
            .Content.ReadFromJsonAsync<BoardSummary>(Ct);
        var second = await (await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Second"), Ct))
            .Content.ReadFromJsonAsync<BoardSummary>(Ct);
        var ownView = await carol.BoardAsync(own!.Id);

        var asOutsider = await MoveAsync(carol, board, card, board.List("Done").Id, 0);
        var cardThroughOwnBoard = await MoveAsync(carol, ownView, card, board.List("Done").Id, 0);
        var toAnotherBoardsList = await MoveAsync(alice, await alice.BoardAsync(second!.Id), card, board.List("Done").Id, 0);
        var intoForeignList = await alice.PostAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{card.Id}/move", new MoveCardRequest(Guid.NewGuid(), 0, 1), Ct);

        Assert.All(
            [asOutsider, cardThroughOwnBoard, toAnotherBoardsList, intoForeignList],
            r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(1, (await alice.BoardAsync(board.Id)).Card(card.Title).Version);
    }
}
