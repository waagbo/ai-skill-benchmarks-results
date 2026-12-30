using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Tests;

public class SignInTests(ServerFixture server)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Every API route the server has, with its parameters filled in. A new endpoint is covered by itself.</summary>
    internal static List<(string Method, string Url)> ApiRoutes(ServerFixture server, Guid boardId) =>
        server.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api/", StringComparison.Ordinal))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Select(method => (
                method,
                "/" + string.Join('/', e.RoutePattern.PathSegments.Select(segment => string.Concat(segment.Parts.Select(part => part switch
                {
                    Microsoft.AspNetCore.Routing.Patterns.RoutePatternLiteralPart literal => literal.Content,
                    Microsoft.AspNetCore.Routing.Patterns.RoutePatternParameterPart { Name: "boardId" } => boardId.ToString(),
                    _ => Guid.NewGuid().ToString(),
                }))))))
            ?? [])
            .ToList();

    [Fact]
    public async Task Without_a_sign_in_every_endpoint_but_the_sign_in_itself_answers_401()
    {
        var routes = ApiRoutes(server, Guid.NewGuid()).Where(r => !r.Url.EndsWith("/auth/login", StringComparison.Ordinal)).ToList();
        var client = server.Anonymous();

        Assert.True(routes.Count >= 20, $"Only found {routes.Count} routes.");
        foreach (var (method, url) in routes)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };
            var response = await client.SendAsync(request, Ct);
            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {url} gave {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Signing_in_gives_a_session_and_signing_out_ends_it()
    {
        var client = await server.SignIn("alice");

        var me = await TestBoard.Body<UserDto>(await client.GetAsync("/api/auth/me", Ct));
        Assert.Equal("Alice Berg", me.Name);

        TestBoard.AssertStatus(HttpStatusCode.NoContent, await client.PostAsync("/api/auth/logout", null, Ct));
        TestBoard.AssertStatus(HttpStatusCode.Unauthorized, await client.GetAsync("/api/auth/me", Ct));
    }

    [Fact]
    public async Task The_session_cookie_is_out_of_reach_of_scripts_and_of_other_sites()
    {
        var response = await server.Anonymous().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("alice@example.test", DevelopmentSeeder.Password), Ct);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    public async Task A_wrong_address_and_a_wrong_password_get_the_same_answer(string email, string password)
    {
        var response = await server.Anonymous().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

        TestBoard.AssertStatus(HttpStatusCode.Unauthorized, response);
        Assert.Equal("Wrong email or password.", (await response.Content.ReadFromJsonAsync<ErrorDto>(Ct))!.Message);
    }

    [Fact]
    public async Task Ten_wrong_passwords_lock_the_account()
    {
        var email = await NewUser();
        var client = server.Anonymous();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            await SignIn(client, email, "wrong");
        }

        TestBoard.AssertStatus(HttpStatusCode.Unauthorized, await SignIn(client, email, DevelopmentSeeder.Password));
    }

    [Fact]
    public async Task Guesses_made_at_the_same_time_are_all_counted()
    {
        var email = await NewUser();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => SignIn(server.Anonymous(), email, "wrong")));

        TestBoard.AssertStatus(HttpStatusCode.Unauthorized, await SignIn(server.Anonymous(), email, DevelopmentSeeder.Password));
    }

    [Fact]
    public async Task Correct_sign_ins_made_at_the_same_time_after_a_wrong_one_all_succeed()
    {
        var email = await NewUser();
        await SignIn(server.Anonymous(), email, "wrong");

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => SignIn(server.Anonymous(), email, DevelopmentSeeder.Password)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
    }

    private static Task<HttpResponseMessage> SignIn(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

    /// <summary>A user of its own, for tests that would lock or disturb a seeded one.</summary>
    private async Task<string> NewUser()
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        await using var scope = server.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var result = await users.CreateAsync(
            new AppUser { UserName = email, Email = email, DisplayName = "Test User" }, DevelopmentSeeder.Password);
        Assert.True(result.Succeeded);
        return email;
    }

    [Fact]
    public async Task A_change_without_the_anti_forgery_header_is_refused()
    {
        var client = await server.SignIn("alice");
        client.DefaultRequestHeaders.Remove(ApiHeaders.Csrf);

        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest("Forged"), Ct);

        TestBoard.AssertStatus(HttpStatusCode.BadRequest, response);
    }

    [Fact]
    public async Task An_unknown_api_address_is_not_the_web_page()
    {
        var client = await server.SignIn("alice");
        TestBoard.AssertStatus(HttpStatusCode.NotFound, await client.GetAsync("/api/nothing-here", Ct));
    }
}
