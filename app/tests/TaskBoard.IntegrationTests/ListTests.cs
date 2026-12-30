using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class ListTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Client, BoardDto Board)> SignedInAsync(AppFactory app, string email = "bob@example.test")
    {
        var client = await app.SignInAsync(email);
        return (client, await client.SeededBoardAsync());
    }

    private static Task<HttpResponseMessage> AddAsync(HttpClient client, Guid boardId, string name) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new ListNameRequest(name), Ct);

    private static Task<HttpResponseMessage> RenameAsync(HttpClient client, Guid boardId, Guid listId, string name) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/lists/{listId}", new ListNameRequest(name), Ct);

    private static Task<HttpResponseMessage> MoveAsync(HttpClient client, Guid boardId, Guid listId, int offset) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(offset), Ct);

    private static Task<HttpResponseMessage> RemoveAsync(HttpClient client, Guid boardId, Guid listId) =>
        client.DeleteAsync($"/api/boards/{boardId}/lists/{listId}", Ct);

    private static string[] Names(BoardDto board) => board.Lists.Select(l => l.Name).ToArray();

    [Fact]
    public async Task A_new_list_goes_at_the_end()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await AddAsync(bob, board.Id, "  Released ");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(["Backlog", "In progress", "Review", "Done", "Released"], Names(await bob.BoardAsync(board.Id)));
    }

    [Fact]
    public async Task Renaming_keeps_the_last_name_written()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var review = board.List("Review").Id;

        await RenameAsync(bob, board.Id, review, "Checking");
        var response = await RenameAsync(bob, board.Id, review, "Testing");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["Backlog", "In progress", "Testing", "Done"], Names(await bob.BoardAsync(board.Id)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("12345678901234567890123456789012345678901234567890123456789012345678901234567890123456789012345678901")]
    public async Task A_list_needs_a_name_of_reasonable_length(string name)
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var added = await AddAsync(bob, board.Id, name);
        var renamed = await RenameAsync(bob, board.Id, board.List("Done").Id, name);

        Assert.Equal(HttpStatusCode.BadRequest, added.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, renamed.StatusCode);
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], Names(await bob.BoardAsync(board.Id)));
    }

    [Theory]
    [InlineData("Review", -1, new[] { "Backlog", "Review", "In progress", "Done" })]
    [InlineData("Review", 1, new[] { "Backlog", "In progress", "Done", "Review" })]
    [InlineData("Backlog", -1, new[] { "Backlog", "In progress", "Review", "Done" })]
    public async Task Lists_move_one_step_left_or_right(string list, int offset, string[] expected)
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await MoveAsync(bob, board.Id, board.List(list).Id, offset);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(expected, Names(await bob.BoardAsync(board.Id)));
    }

    [Fact]
    public async Task A_list_with_cards_cannot_be_removed()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        var response = await RemoveAsync(bob, board.Id, board.List("Done").Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains(ListMessages.HasCards, await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(4, (await bob.BoardAsync(board.Id)).Lists.Length);
    }

    [Fact]
    public async Task A_list_holding_only_archived_cards_is_removed_from_view_but_kept()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);
        var done = board.List("Done");
        await app.ArchiveDirectlyAsync(done.Cards[0].Id);

        var response = await RemoveAsync(bob, board.Id, done.Id);
        var again = await RemoveAsync(bob, board.Id, done.Id);
        var rename = await RenameAsync(bob, board.Id, done.Id, "Back again");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, rename.StatusCode);
        Assert.Equal(["Backlog", "In progress", "Review"], Names(await bob.BoardAsync(board.Id)));
        var kept = await app.QueryAsync(db => db.Lists.SingleAsync(l => l.Id == done.Id, Ct));
        Assert.NotNull(kept.RemovedAt);
        Assert.Equal(8, await app.QueryAsync(db => db.Cards.CountAsync(Ct)));
    }

    [Fact]
    public async Task A_card_added_while_its_list_is_being_removed_never_ends_up_on_a_removed_list()
    {
        await using var app = NewApp();
        var (bob, board) = await SignedInAsync(app);

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var created = await (await AddAsync(bob, board.Id, $"Race {attempt}")).Content.ReadFromJsonAsync<ListDto>(Ct);

            var add = bob.PostAsJsonAsync($"/api/boards/{board.Id}/lists/{created!.Id}/cards", new CreateCardRequest("Racing"), Ct);
            var remove = RemoveAsync(bob, board.Id, created.Id);
            var (added, removed) = (await add, await remove);

            Assert.False(
                added.IsSuccessStatusCode && removed.IsSuccessStatusCode,
                $"attempt {attempt}: the card was added and its list removed");
        }
    }

    [Fact]
    public async Task Lists_are_out_of_reach_from_outside_their_board()
    {
        await using var app = NewApp();
        var (_, board) = await SignedInAsync(app, "alice@example.test");
        var carol = await app.SignInAsync("carol@example.test");
        var own = await (await carol.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Hers"), Ct))
            .Content.ReadFromJsonAsync<BoardSummary>(Ct);
        var list = board.List("Review").Id;

        HttpResponseMessage[] responses =
        [
            await AddAsync(carol, board.Id, "Mine"),
            await RenameAsync(carol, board.Id, list, "Mine"),
            await MoveAsync(carol, board.Id, list, 1),
            await RemoveAsync(carol, board.Id, list),
            await RenameAsync(carol, own!.Id, list, "Mine"),
            await MoveAsync(carol, own.Id, list, 1),
            await RemoveAsync(carol, own.Id, list),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
    }
}
