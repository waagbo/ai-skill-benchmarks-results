using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class AddCardTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid boardId, Guid listId, string title) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title), Ct);

    [Fact]
    public async Task A_member_adds_a_card_at_the_end_of_a_list()
    {
        await using var app = NewApp();
        var bob = await app.SignInAsync("bob@example.test");
        var board = await bob.SeededBoardAsync();

        var response = await AddAsync(bob, board.Id, board.List("Review").Id, "  Write the launch post ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var after = await bob.BoardAsync(board.Id);
        Assert.Equal(
            ["Accessibility audit", "Contact form with spam filter", "Write the launch post"],
            after.Titles("Review"));
        Assert.Equal(1, after.Card("Write the launch post").Version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_card_needs_a_title(string? title)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();

        var response = await AddAsync(alice, board.Id, board.List("Done").Id, title!);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await alice.BoardAsync(board.Id)).Titles("Done"));
    }

    [Fact]
    public async Task An_over_long_title_is_refused()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();

        var response = await AddAsync(alice, board.Id, board.List("Done").Id, new string('a', TextLimits.CardTitle + 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Someone_outside_the_board_cannot_add_to_it_even_through_a_board_of_their_own()
    {
        await using var app = NewApp();
        var board = await (await app.SignInAsync("alice@example.test")).SeededBoardAsync();
        var carol = await app.SignInAsync("carol@example.test");
        var own = await (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Hers"), Ct))
            .Content.ReadFromJsonAsync<BoardSummary>(Ct);

        var direct = await AddAsync(carol, board.Id, board.List("Done").Id, "Intruder");
        var throughOwnBoard = await AddAsync(carol, own!.Id, board.List("Done").Id, "Intruder");

        Assert.Equal(HttpStatusCode.NotFound, direct.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, throughOwnBoard.StatusCode);
        Assert.Equal(8, await app.QueryAsync(db => db.Cards.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_removed_list_takes_no_new_cards()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var done = board.List("Done").Id;
        await app.QueryAsync(db => db.Lists.Where(l => l.Id == done)
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.RemovedAt, DateTimeOffset.UtcNow), Ct));

        var response = await AddAsync(alice, board.Id, done, "Too late");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_added_at_the_same_moment_get_their_own_places()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");
        var board = await alice.SeededBoardAsync();
        var done = board.List("Done").Id;

        var responses = await Task.WhenAll(Enumerable.Range(1, 10).Select(n => AddAsync(alice, board.Id, done, $"Card {n}")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var positions = await app.QueryAsync(db => db.Cards.Where(c => c.ListId == done).Select(c => c.Position).ToListAsync(Ct));
        Assert.Equal(Enumerable.Range(0, 11), positions.Order());
    }
}
