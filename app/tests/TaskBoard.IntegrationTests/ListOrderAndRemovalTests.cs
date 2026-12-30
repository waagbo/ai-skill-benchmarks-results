using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class ListOrderAndRemovalTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, ListDto list, ListDirection direction) =>
        client.PostAsJsonAsync($"/api/lists/{list.Id}/move", new MoveListRequest(direction), Ct);

    private static string[] Names(BoardDetail board) => [.. board.Lists.Select(l => l.Name)];

    [Fact]
    public async Task Lists_move_left_and_right_and_stop_at_the_ends()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var bob = await app.SignedInAsync(Clients.Bob);
        var board = await bob.RelaunchAsync();

        (await MoveAsync(bob, board.List("Review"), ListDirection.Left)).EnsureSuccessStatusCode();
        (await MoveAsync(bob, board.List("Backlog"), ListDirection.Right)).EnsureSuccessStatusCode();
        (await MoveAsync(bob, board.List("Done"), ListDirection.Right)).EnsureSuccessStatusCode();

        Assert.Equal(["Review", "Backlog", "In progress", "Done"], Names(await bob.RelaunchAsync()));
    }

    [Fact]
    public async Task A_list_with_cards_is_not_removed()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        var response = await alice.DeleteAsync($"/api/lists/{board.List("Done").Id}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Move or archive", await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(4, (await alice.RelaunchAsync()).Lists.Length);
    }

    [Fact]
    public async Task An_empty_list_disappears_but_stays_in_the_database()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        var done = board.List("Done");
        (await alice.PostAsJsonAsync($"/api/cards/{done.Cards[0].Id}/move", new MoveCardRequest(1, board.List("Review").Id, null), Ct)).EnsureSuccessStatusCode();

        (await alice.DeleteAsync($"/api/lists/{done.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["Backlog", "In progress", "Review"], Names(await alice.RelaunchAsync()));
        var rename = await alice.PutAsJsonAsync($"/api/lists/{done.Id}", new ListNameRequest("Back"), Ct);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
        var add = await alice.PostAsJsonAsync($"/api/lists/{done.Id}/cards", new AddCardRequest("Late"), Ct);
        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        Assert.NotNull((await db.Lists.SingleAsync(l => l.Id == done.Id, Ct)).RemovedAt);
    }

    [Fact]
    public async Task A_card_arriving_while_its_list_is_removed_is_never_lost()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();

        for (var round = 0; round < 8; round++)
        {
            (await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest($"Temp {round}"), Ct)).EnsureSuccessStatusCode();
            var list = (await alice.RelaunchAsync()).List($"Temp {round}");

            var add = alice.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("Just in time"), Ct);
            var remove = alice.DeleteAsync($"/api/lists/{list.Id}", Ct);
            var results = await Task.WhenAll(add, remove);

            Assert.Single(results, r => r.IsSuccessStatusCode);
        }

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        Assert.False(await db.Cards.AnyAsync(c => c.ArchivedAt == null && c.List.RemovedAt != null, Ct));
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_move_or_remove_lists()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var list = (await (await app.SignedInAsync(Clients.Alice)).RelaunchAsync()).List("Done");
        var carol = await app.SignedInAsync(Clients.Carol);

        Assert.Equal(HttpStatusCode.NotFound, (await MoveAsync(carol, list, ListDirection.Left)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await carol.DeleteAsync($"/api/lists/{list.Id}", Ct)).StatusCode);
    }
}
