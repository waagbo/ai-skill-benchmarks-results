using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class BoardOverviewTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static Task<BoardSummary[]?> BoardsOf(HttpClient client) =>
        client.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct);

    [Theory]
    [InlineData("alice@example.test", new[] { "Website relaunch" })]
    [InlineData("bob@example.test", new[] { "Website relaunch" })]
    [InlineData("carol@example.test", new string[0])]
    public async Task People_see_only_the_boards_they_belong_to(string email, string[] expected)
    {
        await using var app = NewApp();
        var client = await app.SignInAsync(email);

        var boards = await BoardsOf(client);

        Assert.Equal(expected, boards!.Select(b => b.Name));
    }

    [Fact]
    public async Task A_new_board_belongs_to_its_creator_and_has_five_labels_and_no_lists()
    {
        await using var app = NewApp();
        var carol = await app.SignInAsync("carol@example.test");

        var response = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Garden  "), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<BoardSummary>(Ct);
        Assert.Equal("Garden", created!.Name);
        Assert.Equal([created], (await BoardsOf(carol))!);
        var board = await app.QueryAsync(db => db.Boards.Include(b => b.Labels).Include(b => b.Lists)
            .Include(b => b.Members).ThenInclude(m => m.User).SingleAsync(b => b.Id == created.Id, Ct));
        var member = Assert.Single(board.Members);
        Assert.Equal("carol@example.test", member.User.Email);
        Assert.Equal(member.UserId, board.OwnerId);
        Assert.Empty(board.Lists);
        Assert.Equal(
            ["Content Purple", "Design Amber", "Development Blue", "Marketing Pink", "Research Teal"],
            board.Labels.OrderBy(l => l.Position).Select(l => $"{l.Name} {l.Color}"));
        var alice = await app.SignInAsync("alice@example.test");
        Assert.DoesNotContain(created.Id, (await BoardsOf(alice))!.Select(b => b.Id));
    }

    [Fact]
    public async Task Boards_are_listed_in_the_order_they_were_created()
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");

        await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Zebra"), Ct);
        await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Apple"), Ct);

        Assert.Equal(["Website relaunch", "Zebra", "Apple"], (await BoardsOf(alice))!.Select(b => b.Name));
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_blank_or_over_long_name_creates_nothing(string? name)
    {
        await using var app = NewApp();
        var alice = await app.SignInAsync("alice@example.test");

        var response = await alice.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name!), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Single((await BoardsOf(alice))!);
    }
}
