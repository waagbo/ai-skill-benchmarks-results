using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class BoardTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task<string[]> BoardNamesAsync(HttpClient client) =>
        [.. (await client.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct))!.Select(b => b.Name)];

    [Fact]
    public async Task Users_see_only_the_boards_they_belong_to()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());

        Assert.Equal(["Website relaunch"], await BoardNamesAsync(await app.SignedInAsync(Clients.Alice)));
        Assert.Equal(["Website relaunch"], await BoardNamesAsync(await app.SignedInAsync(Clients.Bob)));
        Assert.Empty(await BoardNamesAsync(await app.SignedInAsync(Clients.Carol)));
    }

    [Fact]
    public async Task The_creator_owns_a_new_board_which_nobody_else_sees()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var carol = await app.SignedInAsync(Clients.Carol);

        var response = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Offsite  "), Ct);

        response.EnsureSuccessStatusCode();
        var created = await response.Content.ReadFromJsonAsync<BoardSummary>(Ct);
        Assert.Equal("Offsite", created!.Name);
        Assert.Equal(["Offsite"], await BoardNamesAsync(carol));
        Assert.Equal(["Website relaunch"], await BoardNamesAsync(await app.SignedInAsync(Clients.Alice)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_board_needs_a_name(string? name)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var carol = await app.SignedInAsync(Clients.Carol);

        var response = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name!), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await BoardNamesAsync(carol));
    }
}
