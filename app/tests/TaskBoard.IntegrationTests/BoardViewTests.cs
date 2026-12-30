using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class BoardViewTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_member_reads_the_board_with_everything_on_it()
    {
        var bob = await _app.SignInAsync(TestApp.Bob);

        var board = await bob.SeededBoardAsync();

        Assert.Equal(BoardRole.Member, board.Role);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
        Assert.Equal(["Content", "Design", "Development", "Marketing", "Research"], board.Labels.Select(l => l.Name));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        var pricing = board.Card("Design the pricing page");
        Assert.Equal(5, pricing.Checklist.Count);
        Assert.Equal("Compare three layouts", pricing.Checklist[0].Text);
        Assert.StartsWith("Show the three plans", pricing.Description);
    }

    [Fact]
    public async Task A_non_member_is_told_the_board_does_not_exist()
    {
        var alice = await _app.SignInAsync(TestApp.Alice);
        var board = await alice.SeededBoardAsync();
        var carol = await _app.SignInAsync(TestApp.Carol);

        var response = await carol.GetAsync($"/api/boards/{board.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_api_path_is_not_answered_with_the_web_page()
    {
        var alice = await _app.SignInAsync(TestApp.Alice);

        var response = await alice.GetAsync("/api/nothing", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
