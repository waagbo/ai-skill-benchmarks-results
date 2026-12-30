using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class DeleteBoardTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    private static async Task<(HttpClient Alice, BoardDto Board)> OwnerAsync(AppFactory app)
    {
        var alice = await app.SignInAsync("alice@example.test");
        return (alice, await alice.SeededBoardAsync());
    }

    private static Task<HttpResponseMessage> DeleteAsync(HttpClient client, Guid boardId) =>
        client.DeleteAsync($"/api/boards/{boardId}", Ct);

    [Theory]
    [InlineData("bob@example.test", HttpStatusCode.Forbidden)]
    [InlineData("carol@example.test", HttpStatusCode.NotFound)]
    public async Task Only_the_owner_can_delete_a_board(string email, HttpStatusCode expected)
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);

        var response = await DeleteAsync(await app.SignInAsync(email), board.Id);

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(board.Name, (await alice.BoardAsync(board.Id)).Name);
    }

    [Fact]
    public async Task A_deleted_board_is_gone_for_everyone_but_its_data_stays()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var bob = await app.SignInAsync("bob@example.test");

        var response = await DeleteAsync(alice, board.Id);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await alice.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct))!);
        Assert.Empty((await bob.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct))!);
        Assert.NotNull((await app.QueryAsync(db => db.Boards.SingleAsync(Ct))).DeletedAt);
        Assert.Equal(8, await app.QueryAsync(db => db.Cards.CountAsync(Ct)));
        Assert.Equal(4, await app.QueryAsync(db => db.Lists.CountAsync(Ct)));
        Assert.Equal(HttpStatusCode.NotFound, (await DeleteAsync(alice, board.Id)).StatusCode);
    }

    [Fact]
    public async Task After_deletion_every_route_of_the_board_answers_not_found_even_to_its_owner()
    {
        await using var app = NewApp();
        var (alice, board) = await OwnerAsync(app);
        var ids = new Dictionary<string, Guid>
        {
            ["boardId"] = board.Id,
            ["listId"] = board.Lists[0].Id,
            ["cardId"] = board.Lists[0].Cards[0].Id,
            ["labelId"] = board.Labels[0].Id,
            ["userId"] = board.Members[1].UserId,
        };
        var routes = app.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/boards/{boardId", StringComparison.Ordinal))
            .SelectMany(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods
                .Select(method => (Method: method, Pattern: endpoint.RoutePattern.RawText!)))
            .ToList();
        await DeleteAsync(alice, board.Id);

        Assert.True(routes.Count >= 17, $"only {routes.Count} board routes found");
        foreach (var (method, pattern) in routes)
        {
            var path = System.Text.RegularExpressions.Regex.Replace(pattern, "{(\\w+)[^}]*}", match => ids[match.Groups[1].Value].ToString());
            var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };

            var response = await alice.SendAsync(request, Ct);

            Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {pattern}: {response.StatusCode}");
        }
    }
}
