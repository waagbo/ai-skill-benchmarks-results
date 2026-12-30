using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class CardMoveTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private HttpClient _bob = null!;
    private BoardDto _board = null!;

    public async ValueTask InitializeAsync()
    {
        _bob = await _app.SignInAsync(TestApp.Bob);
        _board = await _bob.SeededBoardAsync();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<string[]> TitlesAsync(string list) =>
        [.. (await _bob.BoardAsync(_board.Id)).List(list).Cards.Select(c => c.Title)];

    private Task<HttpResponseMessage> MoveAsync(CardDto card, string list, int index) =>
        _bob.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(_board.List(list).Id, index, card.Version), Ct);

    [Fact]
    public async Task A_new_card_goes_to_the_bottom_of_its_list()
    {
        var response = await _bob.PostAsJsonAsync(
            $"/api/lists/{_board.List("Review").Id}/cards", new AddCardRequest("  Check links  "), Ct);

        response.EnsureSuccessStatusCode();
        Assert.Equal(["Accessibility audit", "Contact form with spam filter", "Check links"], await TitlesAsync("Review"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_card_needs_a_title(string title)
    {
        var response = await _bob.PostAsJsonAsync($"/api/lists/{_board.List("Done").Id}/cards", new AddCardRequest(title), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_card_moves_within_its_list()
    {
        (await MoveAsync(_board.Card("Collect customer quotes"), "Backlog", 0)).EnsureSuccessStatusCode();

        Assert.Equal(["Collect customer quotes", "Write the redirect map", "Choose an analytics tool"], await TitlesAsync("Backlog"));
    }

    [Fact]
    public async Task A_card_moves_to_a_position_in_another_list()
    {
        (await MoveAsync(_board.Card("Write the redirect map"), "Review", 1)).EnsureSuccessStatusCode();

        Assert.Equal(["Accessibility audit", "Write the redirect map", "Contact form with spam filter"], await TitlesAsync("Review"));
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], await TitlesAsync("Backlog"));
    }

    [Fact]
    public async Task Only_the_moved_card_gets_a_new_version()
    {
        var card = _board.Card("Collect customer quotes");

        (await MoveAsync(card, "Backlog", 0)).EnsureSuccessStatusCode();

        var after = await _bob.BoardAsync(_board.Id);
        Assert.Equal(card.Version + 1, after.Card(card.Title).Version);
        Assert.Equal(_board.Card("Write the redirect map").Version, after.Card("Write the redirect map").Version);
    }

    [Fact]
    public async Task A_move_based_on_an_outdated_card_is_refused()
    {
        var card = _board.Card("Write the redirect map");
        (await MoveAsync(card, "Review", 0)).EnsureSuccessStatusCode();

        var second = await MoveAsync(card, "Done", 0);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Contains("Write the redirect map", await TitlesAsync("Review"));
    }

    [Fact]
    public async Task A_card_cannot_be_moved_into_a_removed_list()
    {
        (await _bob.PostAsJsonAsync($"/api/boards/{_board.Id}/lists", new ListNameRequest("Gone"), Ct)).EnsureSuccessStatusCode();
        var list = (await _bob.BoardAsync(_board.Id)).List("Gone");
        (await _bob.DeleteAsync($"/api/lists/{list.Id}", Ct)).EnsureSuccessStatusCode();
        var card = _board.Card("Write the redirect map");

        var response = await _bob.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(list.Id, 0, card.Version), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task A_card_cannot_be_moved_to_another_board()
    {
        var created = await _bob.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Other"), Ct);
        var other = (await created.Content.ReadFromJsonAsync<BoardSummaryDto>(Ct))!;
        (await _bob.PostAsJsonAsync($"/api/boards/{other.Id}/lists", new ListNameRequest("Inbox"), Ct)).EnsureSuccessStatusCode();
        var inbox = (await _bob.BoardAsync(other.Id)).List("Inbox");
        var card = _board.Card("Write the redirect map");

        var response = await _bob.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(inbox.Id, 0, card.Version), Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Empty((await _bob.BoardAsync(other.Id)).List("Inbox").Cards);
    }

    [Fact]
    public async Task A_non_member_cannot_add_or_move_cards()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);
        var card = _board.Card("Write the redirect map");

        var add = await carol.PostAsJsonAsync($"/api/lists/{card.ListId}/cards", new AddCardRequest("x"), Ct);
        var move = await carol.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(card.ListId, 2, card.Version), Ct);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, move.StatusCode);
    }
}
