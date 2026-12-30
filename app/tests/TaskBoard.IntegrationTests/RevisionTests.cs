using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>The number an open board watches to learn that something has changed.</summary>
public sealed class RevisionTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task<long> StoredAsync(BoardApp app, Guid board)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        return await db.Boards.Where(b => b.Id == board).Select(b => b.Revision).SingleAsync(Ct);
    }

    private static async Task<long> AskedAsync(HttpClient client, Guid board) =>
        (await client.GetFromJsonAsync<BoardRevision>($"/api/boards/{board}/revision", Ct))!.Revision;

    [Fact]
    public async Task Every_change_raises_the_revision()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var b = (await alice.RelaunchAsync()).Id;
        var called = new List<string>();

        async Task ChangesAsync(string method, string route, string url, object? body = null)
        {
            var before = await StoredAsync(app, b);
            using var request = new HttpRequestMessage(new HttpMethod(method), url)
            {
                Content = body is null ? null : JsonContent.Create(body, body.GetType()),
            };
            var response = await alice.SendAsync(request, Ct);
            Assert.True(response.IsSuccessStatusCode, $"{method} {route} gave {(int)response.StatusCode}");
            Assert.True(await StoredAsync(app, b) == before + 1, $"{method} {route} did not raise the revision");
            called.Add($"{method} {route}");
        }

        const string B = "/api/boards/{boardId:guid}", L = "/api/lists/{listId:guid}", C = "/api/cards/{cardId:guid}";
        await ChangesAsync("POST", B + "/lists", $"/api/boards/{b}/lists", new ListNameRequest("New"));
        var list = (await alice.BoardAsync(b)).List("New").Id;
        await ChangesAsync("PUT", L, $"/api/lists/{list}", new ListNameRequest("Renamed"));
        await ChangesAsync("POST", L + "/move", $"/api/lists/{list}/move", new MoveListRequest(ListDirection.Left));
        await ChangesAsync("POST", L + "/cards", $"/api/lists/{list}/cards", new AddCardRequest("New card"));
        var card = (await alice.BoardAsync(b)).Card("New card").Id;
        await ChangesAsync("PUT", C, $"/api/cards/{card}", (await alice.CardAsync(card)).Unchanged());
        var done = (await alice.BoardAsync(b)).List("Done").Id;
        await ChangesAsync("POST", C + "/move", $"/api/cards/{card}/move", new MoveCardRequest(2, done, null));
        await ChangesAsync("POST", C + "/comments", $"/api/cards/{card}/comments", new AddCommentRequest("x"));
        var comment = (await alice.GetFromJsonAsync<CommentDto[]>($"/api/cards/{card}/comments", Ct))![0].Id;
        await ChangesAsync("DELETE", "/api/comments/{commentId:guid}", $"/api/comments/{comment}");
        await ChangesAsync("POST", C + "/archive", $"/api/cards/{card}/archive", new CardVersionRequest(3));
        await ChangesAsync("POST", C + "/restore", $"/api/cards/{card}/restore", new CardVersionRequest(4));
        await ChangesAsync("POST", B + "/labels", $"/api/boards/{b}/labels", new CreateLabelRequest("New", LabelColor.Blue));
        var label = (await alice.BoardAsync(b)).Labels.Single(l => l.Name == "New").Id;
        await ChangesAsync("PUT", "/api/labels/{labelId:guid}", $"/api/labels/{label}", new RenameLabelRequest("Newer"));
        await ChangesAsync("DELETE", L, $"/api/lists/{list}");
        var carol = "/api/boards/{boardId:guid}/members/{userId:guid}";
        await ChangesAsync("POST", B + "/members", $"/api/boards/{b}/members", new AddMemberRequest(Clients.Carol, BoardRole.Viewer));
        var id = (await alice.BoardAsync(b)).Members.Single(m => m.Name == "Carol Dahl").UserId;
        await ChangesAsync("PUT", carol, $"/api/boards/{b}/members/{id}", new ChangeRoleRequest(BoardRole.Editor));
        await ChangesAsync("DELETE", carol, $"/api/boards/{b}/members/{id}");
        Assert.Equal(await StoredAsync(app, b), (await alice.BoardAsync(b)).Revision);
        Assert.Equal(await StoredAsync(app, b), await AskedAsync(alice, b));
        await ChangesAsync("DELETE", B, $"/api/boards/{b}");

        // Nothing that changes something on a board may be left out above.
        var mapped = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal) && e.RoutePattern.RawText.Contains(":guid"))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(m => $"{m} {e.RoutePattern.RawText}"))
            .Where(call => !call.StartsWith("GET ", StringComparison.Ordinal));
        Assert.Equal(mapped.Order(), called.Distinct().Order());
    }

    [Fact]
    public async Task A_refused_change_does_not_raise_it()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var bob = await app.SignedInAsync(Clients.Bob);
        var carol = await app.SignedInAsync(Clients.Carol);
        var board = await alice.RelaunchAsync();
        var list = board.List("Review");
        var card = await alice.CardAsync(list.Cards[0].Id);
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var before = await StoredAsync(app, board.Id);

        HttpResponseMessage[] responses =
        [
            await alice.SaveAsync(card.Id, card.Unchanged() with { Version = card.Version - 1 }),
            await alice.SaveAsync(card.Id, card.Unchanged() with { Title = "" }),
            await bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("x"), Ct),
            await carol.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("x"), Ct),
            await alice.DeleteAsync($"/api/lists/{list.Id}", Ct),
            // Dropped where it already is: nothing to write.
            await alice.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(card.Version, list.Id, list.Cards[1].Id), Ct),
        ];

        Assert.Equal([409, 400, 403, 404, 409, 204], responses.Select(r => (int)r.StatusCode));
        Assert.Equal(before, await StoredAsync(app, board.Id));
    }

    [Fact]
    public async Task Members_ask_for_it_others_get_404()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.RelaunchAsync();
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var url = $"/api/boards/{board.Id}/revision";

        Assert.Equal(board.Revision, await AskedAsync(await app.SignedInAsync(Clients.Bob), board.Id));
        Assert.Equal(HttpStatusCode.NotFound, (await (await app.SignedInAsync(Clients.Carol)).GetAsync(url, Ct)).StatusCode);

        (await alice.DeleteAsync($"/api/boards/{board.Id}", Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.NotFound, (await alice.GetAsync(url, Ct)).StatusCode);
    }

    [Fact]
    public async Task A_board_read_while_it_changes_is_never_half_changed()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var writer = await app.SignedInAsync(Clients.Bob);
        var board = await alice.RelaunchAsync();
        var id = board.Card("Write the redirect map").Id;

        // Each save gives the card as many checklist items as its title says.
        async Task SaveAsync(int items)
        {
            var card = await writer.CardAsync(id);
            var change = card.Unchanged() with
            {
                Title = $"{items}",
                Checklist = [.. Enumerable.Range(0, items).Select(n => new ChecklistItemDto(null, $"Item {n}", false))],
            };
            (await writer.SaveAsync(id, change)).EnsureSuccessStatusCode();
        }

        await SaveAsync(1);
        using var reading = new CancellationTokenSource();
        var writing = Task.Run(async () =>
        {
            for (var n = 0; !reading.IsCancellationRequested; n++)
            {
                await SaveAsync(1 + n % 5);
            }
        }, Ct);

        try
        {
            for (var i = 0; i < 150; i++)
            {
                var card = (await alice.BoardAsync(board.Id)).Lists[0].Cards.Single(c => c.Id == id);
                Assert.Equal(card.Title, $"{card.ChecklistTotal}");
            }
        }
        finally
        {
            await reading.CancelAsync();
            await writing;
        }
    }
}
