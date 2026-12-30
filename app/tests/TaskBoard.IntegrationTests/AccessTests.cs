using System.Net;
using System.Text;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace TaskBoard.IntegrationTests;

public class AccessTests(PostgresServer postgres)
{
    // Has every field that any request of the API takes, so that each request reaches the access check.
    private static readonly string AnyBody = $$"""
        {"id":"{{Guid.NewGuid()}}","name":"x","expectedName":"x","index":0,"title":"x","email":"carol@example.test","color":0,
         "changeId":"{{Guid.NewGuid()}}","version":0,"listId":"{{Guid.NewGuid()}}","beforeCardId":null,"description":"",
         "dueDate":null,"labelIds":[],"assigneeIds":[],"checklist":[]}
        """;

    /// <summary>Every address of the API, read from the running application so that a new one cannot be forgotten.</summary>
    private static List<(string Method, string Route)> Routes(TestApp app) =>
        [.. app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api") && e.Metadata.GetMetadata<HttpMethodMetadata>() is not null)
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods.Select(m => (m, e.RoutePattern.RawText!)))];

    private static HttpRequestMessage Request(string method, string route, Guid board)
    {
        var url = route.Replace("{boardId:guid}", board.ToString());
        url = System.Text.RegularExpressions.Regex.Replace(url, @"\{[^}]+\}", _ => Guid.NewGuid().ToString());
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method is "POST" or "PUT")
        {
            request.Content = new StringContent(AnyBody, Encoding.UTF8, "application/json");
        }

        return request;
    }

    [Fact]
    public async Task Without_a_sign_in_nothing_but_signing_in_is_available()
    {
        await using var team = await Team.CreateAsync(postgres);
        var routes = Routes(team.App).Where(r => r.Route != "/api/auth/login").ToList();
        Assert.True(routes.Count >= 20, $"Only {routes.Count} addresses found.");

        foreach (var (method, route) in routes)
        {
            var response = await team.App.Browser().SendAsync(Request(method, route, team.Board), TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {route}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task For_a_user_who_is_not_a_member_every_address_of_a_board_says_board_not_found()
    {
        await using var team = await Team.CreateAsync(postgres);
        var routes = Routes(team.App).Where(r => r.Route.Contains("{boardId")).ToList();
        Assert.True(routes.Count >= 15, $"Only {routes.Count} addresses found.");

        foreach (var (method, route) in routes)
        {
            var response = await team.Carol.SendAsync(Request(method, route, team.Board), TestContext.Current.CancellationToken);
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            Assert.True(response.StatusCode == HttpStatusCode.NotFound && body.Contains("board_not_found"), $"{method} {route}: {response.StatusCode} {body}");
        }
    }
}
