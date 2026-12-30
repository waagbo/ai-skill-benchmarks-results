using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Who reaches what. The requests come from the server's own list of endpoints, so a new one is covered.</summary>
public sealed class AccessTests(AppFixture app)
{
    private static readonly string[] Open = ["/api/auth/antiforgery", "/api/auth/login"];

    private IEnumerable<(HttpMethod Method, string Route)> ApiEndpoints() =>
        from endpoint in app.Server.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
        let route = "/" + endpoint.RoutePattern.RawText!.TrimStart('/').TrimEnd('/')
        where route.StartsWith("/api/")
        from method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"]
        select (new HttpMethod(method), route);

    private static string Fill(string route, Guid board, Guid other) => string.Join('/', route.Split('/')
        .Select(part => part.StartsWith("{boardId") ? board.ToString()
            : part.StartsWith('{') ? other.ToString()
            : part))
        .TrimStart('/');

    [Fact]
    public async Task Without_a_session_every_request_but_sign_in_is_refused()
    {
        using var browser = app.Server.Browser();
        var endpoints = ApiEndpoints().Where(e => !Open.Contains(e.Route)).ToList();
        Assert.True(endpoints.Count >= 18, "The list of endpoints looks incomplete.");

        foreach (var (method, route) in endpoints)
        {
            var response = await browser.SendAsync(
                method, Fill(route, Guid.NewGuid(), Guid.NewGuid()), method == HttpMethod.Get ? null : new { });

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {route}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task To_someone_else_a_board_answers_like_one_that_does_not_exist()
    {
        using var board = await TestBoard.CreateAsync(app.Server, "To do");
        var card = await board.AddCardAsync("To do", "Secret");
        using var stranger = await app.Server.SignedInAsync(await app.Server.NewUserAsync());
        var endpoints = ApiEndpoints().Where(e => e.Route.Contains("{boardId")).ToList();
        Assert.True(endpoints.Count >= 17, "The list of endpoints looks incomplete.");

        foreach (var (method, route) in endpoints)
        {
            var body = method == HttpMethod.Get ? null : new { };
            var theirs = await stranger.SendAsync(method, Fill(route, board.Id, card), body);
            var none = await stranger.SendAsync(method, Fill(route, Guid.NewGuid(), card), body);

            Assert.True(theirs.StatusCode == HttpStatusCode.NotFound, $"{method} {route}: {theirs.StatusCode}");
            Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await theirs.RefusalAsync());
            Assert.Equal((HttpStatusCode.NotFound, ErrorCodes.BoardNotFound), await none.RefusalAsync());
        }

        Assert.Empty(await stranger.GetAsync<List<BoardSummaryDto>>("api/boards"));
        Assert.Equal(["Secret"], await board.TitlesAsync("To do"));
    }

    [Fact]
    public async Task An_unknown_API_path_is_not_answered_with_the_page()
    {
        using var browser = await app.Server.SignedInAsync("alice@example.test");

        var response = await browser.SendAsync(HttpMethod.Get, "api/nothing");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
