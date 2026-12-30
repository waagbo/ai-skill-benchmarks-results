using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>Every endpoint that names something on a board, called with real ids and valid bodies.</summary>
public sealed class AccessTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed record Call(string Method, string Route, string Url, object? Body = null);

    private static async Task<(List<Call> Calls, BoardDetail Board)> CallsAsync(HttpClient alice)
    {
        var commented = (await alice.RelaunchAsync()).List("Review").Cards[0].Id;
        (await alice.PostAsJsonAsync($"/api/cards/{commented}/comments", new AddCommentRequest("x"), Ct)).EnsureSuccessStatusCode();
        var comment = (await alice.GetFromJsonAsync<CommentDto[]>($"/api/cards/{commented}/comments", Ct))!.Last().Id;
        var board = await alice.RelaunchAsync();
        var list = board.List("Review");
        var card = await alice.CardAsync(list.Cards[0].Id);
        var bob = board.Members.Single(m => m.Name == "Bob Lind").UserId;
        var (b, l, c, label) = (board.Id, list.Id, card.Id, board.Labels[0].Id);
        const string B = "/api/boards/{boardId:guid}", L = "/api/lists/{listId:guid}", C = "/api/cards/{cardId:guid}";

        return (
        [
            new("GET", B, $"/api/boards/{b}"),
            new("DELETE", B, $"/api/boards/{b}"),
            new("GET", B + "/revision", $"/api/boards/{b}/revision"),
            new("POST", B + "/lists", $"/api/boards/{b}/lists", new ListNameRequest("x")),
            new("GET", B + "/archived-cards", $"/api/boards/{b}/archived-cards"),
            new("POST", B + "/labels", $"/api/boards/{b}/labels", new CreateLabelRequest("x", LabelColor.Blue)),
            new("POST", B + "/members", $"/api/boards/{b}/members", new AddMemberRequest(Clients.Carol, BoardRole.Editor)),
            new("PUT", B + "/members/{userId:guid}", $"/api/boards/{b}/members/{bob}", new ChangeRoleRequest(BoardRole.Viewer)),
            new("DELETE", B + "/members/{userId:guid}", $"/api/boards/{b}/members/{bob}"),
            new("PUT", "/api/labels/{labelId:guid}", $"/api/labels/{label}", new RenameLabelRequest("x")),
            new("PUT", L, $"/api/lists/{l}", new ListNameRequest("x")),
            new("DELETE", L, $"/api/lists/{l}"),
            new("POST", L + "/move", $"/api/lists/{l}/move", new MoveListRequest(ListDirection.Left)),
            new("POST", L + "/cards", $"/api/lists/{l}/cards", new AddCardRequest("x")),
            new("GET", C, $"/api/cards/{c}"),
            new("PUT", C, $"/api/cards/{c}", card.Unchanged()),
            new("POST", C + "/move", $"/api/cards/{c}/move", new MoveCardRequest(card.Version, l, null)),
            new("POST", C + "/archive", $"/api/cards/{c}/archive", new CardVersionRequest(card.Version)),
            new("GET", C + "/comments", $"/api/cards/{c}/comments"),
            new("POST", C + "/comments", $"/api/cards/{c}/comments", new AddCommentRequest("x")),
            new("DELETE", "/api/comments/{commentId:guid}", $"/api/comments/{comment}"),
            new("POST", C + "/restore", $"/api/cards/{c}/restore", new CardVersionRequest(card.Version)),
        ], board);
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, Call call)
    {
        using var request = new HttpRequestMessage(new HttpMethod(call.Method), call.Url)
        {
            Content = call.Body is null ? null : JsonContent.Create(call.Body, call.Body.GetType()),
        };
        return await client.SendAsync(request, Ct);
    }

    private static async Task AssertAllNotFoundAsync(HttpClient client, List<Call> calls)
    {
        foreach (var call in calls)
        {
            var response = await SendAsync(client, call);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{call.Method} {call.Route} gave {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task A_non_member_gets_404_everywhere_even_with_real_ids()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var (calls, before) = await CallsAsync(alice);

        await AssertAllNotFoundAsync(await app.SignedInAsync(Clients.Carol), calls);

        Assert.Equivalent(before, await alice.RelaunchAsync(), strict: true);
    }

    [Fact]
    public async Task A_viewer_reads_everything_and_gets_403_on_every_change_with_real_ids()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var (calls, _) = await CallsAsync(alice);
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var before = await alice.RelaunchAsync();
        var bob = await app.SignedInAsync(Clients.Bob);

        foreach (var call in calls)
        {
            var response = await SendAsync(bob, call);
            var expected = call.Method == "GET" ? HttpStatusCode.OK : HttpStatusCode.Forbidden;
            Assert.True(response.StatusCode == expected, $"{call.Method} {call.Route} gave {(int)response.StatusCode}");
        }

        Assert.Equivalent(before, await alice.RelaunchAsync(), strict: true);
    }

    [Fact]
    public async Task No_endpoint_with_an_id_is_missing_from_these_tests()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var (calls, _) = await CallsAsync(await app.SignedInAsync(Clients.Alice));

        var mapped = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal) && e.RoutePattern.RawText.Contains(":guid"))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(m => $"{m} {e.RoutePattern.RawText}"));

        Assert.Equal(mapped.Order(), calls.Select(c => $"{c.Method} {c.Route}").Order());
    }

    [Fact]
    public async Task Only_the_owner_deletes_the_board()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var bob = await app.SignedInAsync(Clients.Bob);
        var board = await bob.RelaunchAsync();

        var response = await bob.DeleteAsync($"/api/boards/{board.Id}", Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(board.Id, (await bob.RelaunchAsync()).Id);
    }

    [Fact]
    public async Task A_deleted_board_is_gone_from_the_app_but_stays_in_the_database()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var (calls, board) = await CallsAsync(alice);

        (await alice.DeleteAsync($"/api/boards/{board.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Empty((await alice.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct))!);
        await AssertAllNotFoundAsync(alice, calls);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        Assert.NotNull((await db.Boards.SingleAsync(Ct)).DeletedAt);
        Assert.Equal(8, await db.Cards.CountAsync(Ct));
    }
}
