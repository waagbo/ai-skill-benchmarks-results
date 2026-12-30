using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class MoveCardTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, CardSummary card, ListDto to, CardSummary? before = null) =>
        client.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(card.Version, to.Id, before?.Id), Ct);

    private static string[] Titles(BoardDetail board, string list) => [.. board.List(list).Cards.Select(c => c.Title)];

    [Fact]
    public async Task Moves_within_a_list_without_changing_the_neighbours_versions()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var bob = await app.SignedInAsync(Clients.Bob);
        var board = await bob.RelaunchAsync();

        var response = await MoveAsync(bob, board.Card("Collect customer quotes"), board.List("Backlog"), board.Card("Write the redirect map"));

        response.EnsureSuccessStatusCode();
        var after = await bob.RelaunchAsync();
        Assert.Equal(["Collect customer quotes", "Write the redirect map", "Choose an analytics tool"], Titles(after, "Backlog"));
        Assert.Equal([2, 1, 1], after.List("Backlog").Cards.Select(c => c.Version));
    }

    [Fact]
    public async Task Moves_between_lists_including_into_an_emptied_one()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        (await MoveAsync(alice, board.Card("Set up the staging environment"), board.List("Review"), board.Card("Contact form with spam filter"))).EnsureSuccessStatusCode();
        (await MoveAsync(alice, board.Card("Write the redirect map"), board.List("Done"))).EnsureSuccessStatusCode();

        var after = await alice.RelaunchAsync();
        Assert.Equal(["Accessibility audit", "Set up the staging environment", "Contact form with spam filter"], Titles(after, "Review"));
        Assert.Equal(["Write the redirect map"], Titles(after, "Done"));
        Assert.Equal(["Choose an analytics tool", "Collect customer quotes"], Titles(after, "Backlog"));
    }

    [Fact]
    public async Task A_move_of_an_outdated_card_writes_nothing()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var seen = await alice.RelaunchAsync();
        var card = seen.Card("Write the redirect map");
        (await MoveAsync(await app.SignedInAsync(Clients.Bob), card, seen.List("Done"))).EnsureSuccessStatusCode();

        var response = await MoveAsync(alice, card, seen.List("Review"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(["Set up the staging environment", "Write the redirect map"], Titles(await alice.RelaunchAsync(), "Done"));
    }

    [Fact]
    public async Task Dropping_a_card_where_it_is_changes_nothing()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        (await MoveAsync(alice, board.Card("Write the redirect map"), board.List("Backlog"), board.Card("Choose an analytics tool"))).EnsureSuccessStatusCode();

        Assert.Equal(1, (await alice.RelaunchAsync()).Card("Write the redirect map").Version);
    }

    [Fact]
    public async Task Non_members_and_lists_of_other_boards_get_404()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        var card = board.Card("Write the redirect map");
        var carol = await app.SignedInAsync(Clients.Carol);
        Assert.Equal(HttpStatusCode.NotFound, (await MoveAsync(carol, card, board.List("Done"))).StatusCode);

        var other = await (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Hers"), Ct)).Content.ReadFromJsonAsync<BoardSummary>(Ct);
        Guid foreignList;
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
            var list = new BoardList { BoardId = other!.Id, Name = "Elsewhere" };
            db.Lists.Add(list);
            await db.SaveChangesAsync(Ct);
            foreignList = list.Id;
        }

        var response = await MoveAsync(alice, card, new ListDto(foreignList, "Elsewhere", []));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cards_moved_at_the_same_moment_get_positions_of_their_own()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        var cards = board.Lists.Where(l => l.Name != "Done").SelectMany(l => l.Cards).ToList();

        var responses = await Task.WhenAll(cards.Select(c => MoveAsync(alice, c, board.List("Done"))));

        Assert.All(responses, r => Assert.True(r.IsSuccessStatusCode));
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var positions = await db.Cards.Where(c => c.List.Name == "Done").Select(c => c.Position).OrderBy(p => p).ToListAsync(Ct);
        Assert.Equal(Enumerable.Range(0, 8), positions);
    }
}
