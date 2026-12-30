using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class AuthTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AppFactory NewApp() => new(postgres.NewDatabase());

    [Fact]
    public async Task Signed_out_the_current_user_is_refused_without_a_redirect()
    {
        await using var app = NewApp();

        var response = await app.CreateClient().GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Signed_out_every_api_route_except_login_is_refused()
    {
        await using var app = NewApp();
        var client = app.CreateClient();
        var routes = app.Services.GetServices<EndpointDataSource>()
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api", StringComparison.Ordinal))
            .SelectMany(endpoint => (endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["GET"])
                .Select(method => (Method: method, Pattern: endpoint.RoutePattern.RawText!)))
            .Where(route => route.Pattern != "/api/auth/login")
            .ToList();

        Assert.NotEmpty(routes);
        foreach (var (method, pattern) in routes)
        {
            var path = System.Text.RegularExpressions.Regex.Replace(pattern, "{[^}]*}", Guid.NewGuid().ToString());
            var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };

            var response = await client.SendAsync(request, Ct);

            Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {pattern}: {response.StatusCode}");
        }
    }

    [Fact]
    public async Task Signing_in_sets_an_http_only_same_site_cookie_that_identifies_the_user()
    {
        await using var app = NewApp();
        var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "Passw0rd!"), Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", Ct);
        Assert.Equal("Alice Berg", me!.DisplayName);
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    [InlineData("", "")]
    public async Task Bad_credentials_are_refused_without_saying_which_part_was_wrong(string email, string password)
    {
        await using var app = NewApp();

        var response = await app.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Contains(AuthMessages.SignInFailed, await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        await using var app = NewApp();
        var client = await app.SignInAsync("alice@example.test");

        var response = await client.PostAsync("/api/auth/logout", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Theory]
    [InlineData(9, HttpStatusCode.OK)]
    [InlineData(10, HttpStatusCode.Unauthorized)]
    public async Task Ten_failed_attempts_lock_the_account(int failures, HttpStatusCode thenWithTheRightPassword)
    {
        await using var app = NewApp();
        var client = app.CreateClient();
        for (var i = 0; i < failures; i++)
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "wrong"), Ct);

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "Passw0rd!"), Ct);

        Assert.Equal(thenWithTheRightPassword, response.StatusCode);
    }

    [Fact]
    public async Task A_lock_lasts_five_minutes()
    {
        await using var app = NewApp();
        var client = app.CreateClient();
        var before = DateTimeOffset.UtcNow;
        for (var i = 0; i < 10; i++)
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", "wrong"), Ct);

        var lockedUntil = await app.QueryAsync(db => db.Users
            .Where(u => u.Email == "alice@example.test").Select(u => u.LockoutEnd).SingleAsync(Ct));

        Assert.NotNull(lockedUntil);
        Assert.InRange(lockedUntil.Value - before, TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(5.5));
    }
}
