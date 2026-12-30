using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

/// <summary>The roles table in SPEC.md, called directly against the API.</summary>
public sealed partial class PermissionTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);
    private HttpClient _alice = null!;
    private BoardDto _board = null!;

    public async ValueTask InitializeAsync()
    {
        _alice = await _app.SignInAsync(TestApp.Alice);
        _board = await _alice.SeededBoardAsync();
    }

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>One request for each row of the table.</summary>
    private async Task<HttpStatusCode> TryAsync(HttpClient client, string row)
    {
        var card = _board.Card("Write the redirect map");
        var board = $"/api/boards/{_board.Id}";

        async Task<HttpStatusCode> Status(Task<HttpResponseMessage> request) => (await request).StatusCode;

        switch (row)
        {
            case "see the board":
                return await Status(client.GetAsync(board, Ct));
            case "add lists":
                return await Status(client.PostAsJsonAsync($"{board}/lists", new ListNameRequest("New"), Ct));
            case "edit cards":
                return await Status(client.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(card.ListId, 1, card.Version), Ct));
            case "see archived cards":
                return await Status(client.GetAsync($"{board}/archived", Ct));
            case "restore cards":
                await _alice.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new ArchiveCardRequest(card.Version), Ct);
                return await Status(client.PostAsJsonAsync($"/api/cards/{card.Id}/restore", new RestoreCardRequest(card.ListId, card.Version + 1), Ct));
            case "remove an empty list":
                await _alice.PostAsJsonAsync($"{board}/lists", new ListNameRequest("Empty"), Ct);
                var empty = (await _alice.BoardAsync(_board.Id)).List("Empty");
                return await Status(client.DeleteAsync($"/api/lists/{empty.Id}", Ct));
            case "add labels":
                return await Status(client.PostAsJsonAsync($"{board}/labels", new AddLabelRequest("New", LabelColor.Blue), Ct));
            case "see the members":
                // The members come with the board.
                return await Status(client.GetAsync(board, Ct));
            case "add members":
                return await Status(client.PostAsJsonAsync($"{board}/members", new AddMemberRequest(TestApp.Carol), Ct));
            case "remove members":
                var bob = _board.Members.Single(m => m.Name == "Bob Lind");
                return await Status(client.DeleteAsync($"{board}/members/{bob.Id}", Ct));
            case "delete the board":
                return await Status(client.DeleteAsync(board, Ct));
            default:
                throw new ArgumentOutOfRangeException(nameof(row), row, null);
        }
    }

    public static TheoryData<string, bool> Rows => new()
    {
        { "see the board", true },
        { "add lists", true },
        { "edit cards", true },
        { "see archived cards", true },
        { "restore cards", true },
        { "remove an empty list", true },
        { "add labels", true },
        { "see the members", true },
        { "add members", false },
        { "remove members", false },
        { "delete the board", false },
    };

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task The_owner_may(string row, bool _)
    {
        var status = await TryAsync(_alice, row);

        Assert.InRange((int)status, 200, 299);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task A_member_may_as_far_as_the_table_says(string row, bool allowed)
    {
        var status = await TryAsync(await _app.SignInAsync(TestApp.Bob), row);

        if (allowed)
            Assert.InRange((int)status, 200, 299);
        else
            Assert.Equal(HttpStatusCode.Forbidden, status);
    }

    [Theory]
    [MemberData(nameof(Rows))]
    public async Task A_non_member_may_not(string row, bool _) =>
        Assert.Equal(HttpStatusCode.NotFound, await TryAsync(await _app.SignInAsync(TestApp.Carol), row));

    [Fact]
    public async Task Every_endpoint_but_sign_in_refuses_a_call_without_a_cookie()
    {
        var anonymous = _app.CreateClient();
        var endpoints = _app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/") && !e.RoutePattern.RawText.Contains("**"))
            .Where(e => e.RoutePattern.RawText != "/api/auth/login")
            .ToList();
        Assert.True(endpoints.Count > 15, $"Only {endpoints.Count} endpoints found.");

        foreach (var endpoint in endpoints)
        {
            var method = endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods[0];
            var path = RouteValue().Replace(endpoint.RoutePattern.RawText!, Guid.NewGuid().ToString());
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method is "POST" or "PUT")
                request.Content = JsonContent.Create(new { });

            var response = await anonymous.SendAsync(request, Ct);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {path}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Of_two_saves_sent_at_once_exactly_one_is_accepted()
    {
        var bob = await _app.SignInAsync(TestApp.Bob);
        var card = _board.Card("Write the redirect map");
        SaveCardRequest Save(string title) => new(card.Version, title, "", card.ListId, null, [], [], []);

        var responses = await Task.WhenAll(
            _alice.PutAsJsonAsync($"/api/cards/{card.Id}", Save("Alice"), Ct),
            bob.PutAsJsonAsync($"/api/cards/{card.Id}", Save("Bob"), Ct));

        Assert.Equal(
            [HttpStatusCode.NoContent, HttpStatusCode.Conflict],
            responses.Select(r => r.StatusCode).Order());
    }

    [GeneratedRegex(@"\{[^}]+\}")]
    private static partial Regex RouteValue();
}
