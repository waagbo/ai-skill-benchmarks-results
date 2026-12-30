using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class BoardOverviewTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(TestApp.Alice, 1)]
    [InlineData(TestApp.Bob, 1)]
    [InlineData(TestApp.Carol, 0)]
    public async Task A_user_sees_only_their_own_boards(string email, int expected)
    {
        var client = await _app.SignInAsync(email);

        var boards = await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct);

        Assert.Equal(expected, boards!.Length);
    }

    [Fact]
    public async Task A_new_board_is_stored_for_its_creator()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);

        var response = await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("  Garden  "), Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var boards = await carol.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct);
        Assert.Equal("Garden", Assert.Single(boards!).Name);
        var alice = await _app.SignInAsync(TestApp.Alice);
        Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task A_board_needs_a_name(string? name)
    {
        var client = await _app.SignInAsync(TestApp.Carol);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest(name!), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task A_name_over_the_limit_is_rejected()
    {
        var client = await _app.SignInAsync(TestApp.Carol);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest(new string('a', Limits.Name + 1)), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
