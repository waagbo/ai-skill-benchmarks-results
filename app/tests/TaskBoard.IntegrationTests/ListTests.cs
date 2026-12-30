using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ListTests(PostgresFixture postgres) : IAsyncLifetime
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

    private async Task<string[]> ListNamesAsync() => [.. (await _bob.BoardAsync(_board.Id)).Lists.Select(l => l.Name)];

    private Task<HttpResponseMessage> AddAsync(string name) =>
        _bob.PostAsJsonAsync($"/api/boards/{_board.Id}/lists", new ListNameRequest(name), Ct);

    private Task<HttpResponseMessage> MoveAsync(string list, int offset) =>
        _bob.PostAsJsonAsync($"/api/lists/{_board.List(list).Id}/move", new MoveListRequest(offset), Ct);

    private async Task<T> InDatabaseAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = _app.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    [Fact]
    public async Task A_new_list_goes_to_the_right_end()
    {
        (await AddAsync("Blocked")).EnsureSuccessStatusCode();

        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Blocked"], await ListNamesAsync());
    }

    [Fact]
    public async Task A_list_can_be_renamed()
    {
        var response = await _bob.PutAsJsonAsync($"/api/lists/{_board.List("Done").Id}", new ListNameRequest("Shipped"), Ct);

        response.EnsureSuccessStatusCode();
        Assert.Equal(["Backlog", "In progress", "Review", "Shipped"], await ListNamesAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task A_list_needs_a_name(string name) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await AddAsync(name)).StatusCode);

    [Fact]
    public async Task Lists_move_left_and_right_and_stay_at_the_ends()
    {
        (await MoveAsync("Review", -1)).EnsureSuccessStatusCode();
        (await MoveAsync("Backlog", -1)).EnsureSuccessStatusCode();
        (await MoveAsync("In progress", 1)).EnsureSuccessStatusCode();

        Assert.Equal(["Backlog", "Review", "Done", "In progress"], await ListNamesAsync());
    }

    [Fact]
    public async Task A_list_with_cards_cannot_be_removed()
    {
        var response = await _bob.DeleteAsync($"/api/lists/{_board.List("Done").Id}", Ct);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Done", await ListNamesAsync());
    }

    [Fact]
    public async Task A_list_whose_cards_are_all_archived_is_hidden_but_kept()
    {
        var id = _board.List("Done").Id;
        await InDatabaseAsync(db => db.Cards.Where(c => c.ListId == id)
            .ExecuteUpdateAsync(c => c.SetProperty(x => x.ArchivedAt, DateTimeOffset.UtcNow), Ct));

        (await _bob.DeleteAsync($"/api/lists/{id}", Ct)).EnsureSuccessStatusCode();

        Assert.DoesNotContain("Done", await ListNamesAsync());
        Assert.NotNull(await InDatabaseAsync(db => db.Lists.Where(l => l.Id == id).Select(l => l.RemovedAt).SingleAsync(Ct)));
    }

    [Fact]
    public async Task A_non_member_cannot_touch_lists()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);
        var id = _board.List("Done").Id;

        HttpResponseMessage[] responses =
        [
            await carol.PostAsJsonAsync($"/api/boards/{_board.Id}/lists", new ListNameRequest("x"), Ct),
            await carol.PutAsJsonAsync($"/api/lists/{id}", new ListNameRequest("x"), Ct),
            await carol.PostAsJsonAsync($"/api/lists/{id}/move", new MoveListRequest(-1), Ct),
            await carol.DeleteAsync($"/api/lists/{id}", Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }

    [Fact]
    public async Task A_member_cannot_delete_the_board()
    {
        var response = await _bob.DeleteAsync($"/api/boards/{_board.Id}", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task A_non_member_deleting_a_board_is_told_it_does_not_exist()
    {
        var carol = await _app.SignInAsync(TestApp.Carol);

        var response = await carol.DeleteAsync($"/api/boards/{_board.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_deleted_board_disappears_for_everyone_and_is_kept()
    {
        var alice = await _app.SignInAsync(TestApp.Alice);

        (await alice.DeleteAsync($"/api/boards/{_board.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Empty((await _bob.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!);
        Assert.Equal(HttpStatusCode.NotFound, (await _bob.GetAsync($"/api/boards/{_board.Id}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AddAsync("x")).StatusCode);
        Assert.Equal(8, await InDatabaseAsync(db => db.Cards.CountAsync(Ct)));
    }
}
