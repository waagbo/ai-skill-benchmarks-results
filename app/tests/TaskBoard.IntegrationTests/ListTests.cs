using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ListTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static string[] Names(BoardDetail board) => [.. board.Lists.Select(l => l.Name)];

    [Fact]
    public async Task A_new_list_goes_last()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var bob = await app.SignedInAsync(Clients.Bob);
        var board = await bob.RelaunchAsync();

        (await bob.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest(" Blocked "), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Blocked"], Names(await bob.RelaunchAsync()));
    }

    [Fact]
    public async Task A_list_can_be_renamed_and_the_last_save_wins()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var list = (await alice.RelaunchAsync()).List("Review");
        var bob = await app.SignedInAsync(Clients.Bob);

        (await alice.PutAsJsonAsync($"/api/lists/{list.Id}", new ListNameRequest("Checking"), Ct)).EnsureSuccessStatusCode();
        (await bob.PutAsJsonAsync($"/api/lists/{list.Id}", new ListNameRequest("QA"), Ct)).EnsureSuccessStatusCode();

        Assert.Equal(["Backlog", "In progress", "QA", "Done"], Names(await alice.RelaunchAsync()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("101 characters")]
    public async Task A_list_needs_a_name_of_up_to_100_characters(string name)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        name = name == "101 characters" ? new string('x', 101) : name;

        var add = await alice.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest(name), Ct);
        var rename = await alice.PutAsJsonAsync($"/api/lists/{board.List("Done").Id}", new ListNameRequest(name), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, add.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, rename.StatusCode);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_add_or_rename_lists()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var board = await (await app.SignedInAsync(Clients.Alice)).RelaunchAsync();
        var carol = await app.SignedInAsync(Clients.Carol);

        var add = await carol.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new ListNameRequest("Mine"), Ct);
        var rename = await carol.PutAsJsonAsync($"/api/lists/{board.List("Done").Id}", new ListNameRequest("Mine"), Ct);

        Assert.Equal(HttpStatusCode.NotFound, add.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
    }
}
