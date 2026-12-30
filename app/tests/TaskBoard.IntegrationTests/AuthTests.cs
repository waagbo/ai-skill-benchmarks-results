using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class AuthTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<BoardApp> StartAsync() => new(await postgres.CreateDatabaseAsync());

    /// <summary>Signs in on a client without a cookie jar and returns the raw cookie.</summary>
    private static async Task<string> SignInForCookieAsync(HttpClient client, string email, string? currentCookie = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(email, Clients.Password)),
        };
        if (currentCookie is not null)
        {
            request.Headers.Add("Cookie", currentCookie);
        }

        var response = await client.SendAsync(request, Ct);
        response.EnsureSuccessStatusCode();
        return response.Headers.GetValues("Set-Cookie").Last(c => c.StartsWith("taskboard=", StringComparison.Ordinal)).Split(';')[0];
    }

    private static async Task<HttpResponseMessage> MeAsync(HttpClient client, string cookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", cookie);
        return await client.SendAsync(request, Ct);
    }

    private static async Task ChangeSessionsAsync(BoardApp app, Action<UserSession> change)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        foreach (var session in await db.Sessions.ToListAsync(Ct))
        {
            change(session);
        }

        await db.SaveChangesAsync(Ct);
    }

    [Fact]
    public async Task Signing_in_returns_the_user_and_an_http_only_strict_session_cookie()
    {
        await using var app = await StartAsync();

        var response = await app.ApiClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(Clients.Alice, Clients.Password), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var user = await response.Content.ReadFromJsonAsync<UserDto>(Ct);
        Assert.Equal(("Alice Berg", Clients.Alice), (user!.Name, user.Email));
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("expires=", cookie);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_the_same_answer()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient();

        var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(Clients.Alice, "nope"), Ct);
        var unknown = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.test", "nope"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        var body = await wrong.Content.ReadAsStringAsync(Ct);
        Assert.Equal("Email or password is incorrect.", System.Text.Json.JsonDocument.Parse(body).RootElement.GetProperty("detail").GetString());
        Assert.False(wrong.Headers.Contains("Set-Cookie"));
        Assert.False(unknown.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task The_cookie_is_useless_without_its_server_side_session()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient(handleCookies: false);
        var cookie = await SignInForCookieAsync(client, Clients.Alice);
        Assert.Equal(HttpStatusCode.OK, (await MeAsync(client, cookie)).StatusCode);

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<BoardDbContext>().Sessions.ExecuteDeleteAsync(Ct);
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await MeAsync(client, cookie)).StatusCode);
    }

    [Fact]
    public async Task After_sign_out_the_old_cookie_is_refused()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient(handleCookies: false);
        var cookie = await SignInForCookieAsync(client, Clients.Alice);

        using var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        logout.Headers.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.NoContent, (await client.SendAsync(logout, Ct)).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await MeAsync(client, cookie)).StatusCode);
    }

    [Theory]
    [InlineData(7, 7, HttpStatusCode.OK)]
    [InlineData(9, 9, HttpStatusCode.Unauthorized)] // 8 hours without use
    [InlineData(25, 0, HttpStatusCode.Unauthorized)] // 24 hours since sign-in, even in use
    public async Task Sessions_end_when_idle_or_too_old(int hoursOld, int hoursIdle, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        var client = app.ApiClient(handleCookies: false);
        var cookie = await SignInForCookieAsync(client, Clients.Alice);

        await ChangeSessionsAsync(app, session =>
        {
            session.CreatedAt = DateTimeOffset.UtcNow.AddHours(-hoursOld);
            session.LastSeenAt = DateTimeOffset.UtcNow.AddHours(-hoursIdle);
        });

        Assert.Equal(expected, (await MeAsync(client, cookie)).StatusCode);
    }

    [Fact]
    public async Task Signing_in_again_replaces_the_previous_session()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient(handleCookies: false);
        var alice = await SignInForCookieAsync(client, Clients.Alice);

        var bob = await SignInForCookieAsync(client, Clients.Bob, currentCookie: alice);

        Assert.Equal(HttpStatusCode.Unauthorized, (await MeAsync(client, alice)).StatusCode);
        var me = await (await MeAsync(client, bob)).Content.ReadFromJsonAsync<UserDto>(Ct);
        Assert.Equal("Bob Lind", me!.Name);
    }

    [Fact]
    public async Task Every_api_endpoint_except_sign_in_answers_401_when_signed_out()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? [])
                .Select(method => (Method: method, Route: e.RoutePattern.RawText!)))
            .Where(e => e.Route.StartsWith("/api/", StringComparison.Ordinal) && e.Route != "/api/auth/login")
            .ToList();
        Assert.NotEmpty(endpoints);

        foreach (var (method, route) in endpoints)
        {
            var url = System.Text.RegularExpressions.Regex.Replace(route, @"\{[^}]+\}", Guid.NewGuid().ToString());
            using var request = new HttpRequestMessage(new HttpMethod(method), url) { Content = JsonContent.Create(new { }) };

            var response = await client.SendAsync(request, Ct);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {route} gave {(int)response.StatusCode}");
        }
    }
}
