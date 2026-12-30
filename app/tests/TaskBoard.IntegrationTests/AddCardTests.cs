using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class AddCardTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_card_goes_to_the_bottom_of_its_list()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var bob = await app.SignedInAsync(Clients.Bob);
        var board = await bob.RelaunchAsync();

        var response = await bob.PostAsJsonAsync($"/api/lists/{board.List("Backlog").Id}/cards", new AddCardRequest("  Ship it  "), Ct);

        response.EnsureSuccessStatusCode();
        var cards = (await bob.RelaunchAsync()).List("Backlog").Cards;
        Assert.Equal("Ship it", cards[^1].Title);
        Assert.Equal(4, cards.Length);
        Assert.Equal(1, cards[^1].Version);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData(null)]
    [InlineData("201 characters")]
    public async Task A_card_needs_a_title_of_up_to_200_characters(string? title)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var list = (await alice.RelaunchAsync()).List("Done");
        title = title == "201 characters" ? new string('x', 201) : title;

        var response = await alice.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest(title!), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await alice.RelaunchAsync()).List("Done").Cards);
    }

    [Fact]
    public async Task Someone_who_is_not_a_member_cannot_add_cards()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var list = (await (await app.SignedInAsync(Clients.Alice)).RelaunchAsync()).List("Done");
        var carol = await app.SignedInAsync(Clients.Carol);

        var response = await carol.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("Mine"), Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
