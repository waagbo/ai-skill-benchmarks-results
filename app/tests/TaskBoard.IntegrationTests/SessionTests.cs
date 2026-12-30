using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class SessionTests(PostgresServer postgres)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static async Task<(TestApp App, string Cookie)> SignedInAsync(PostgresServer postgres, string environment = "Testing", Dictionary<string, string?>? settings = null)
    {
        var app = new TestApp(postgres, environment, settings);
        await app.CreateUserAsync("alice@example.test", "Alice Berg");
        var login = await app.Browser().PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", TestApp.Password), Cancel);
        return (app, Assert.Single(login.Headers.GetValues("Set-Cookie")));
    }

    private static async Task<HttpStatusCode> MeAsync(TestApp app, string setCookie)
    {
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("Cookie", setCookie.Split(';')[0]);
        return (await client.SendAsync(request, Cancel)).StatusCode;
    }

    [Fact]
    public async Task The_cookie_is_hidden_from_scripts_same_site_secure_and_not_persistent()
    {
        var (app, cookie) = await SignedInAsync(postgres);
        await using var _ = app;

        var attributes = cookie.ToLowerInvariant().Split("; ");

        Assert.Contains("httponly", attributes);
        Assert.Contains("samesite=strict", attributes);
        Assert.Contains("secure", attributes);
        Assert.DoesNotContain(attributes, a => a.StartsWith("expires=") || a.StartsWith("max-age="));
    }

    [Fact]
    public async Task In_development_the_cookie_also_works_over_http()
    {
        await using var app = new TestApp(postgres, "Development");
        await app.CreateUserAsync("dev@example.test", "Dev User");
        var browser = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("http://localhost") });
        browser.DefaultRequestHeaders.Add("X-TaskBoard", "1");

        var login = await browser.PostAsJsonAsync("/api/auth/login", new LoginRequest("dev@example.test", TestApp.Password), Cancel);

        Assert.DoesNotContain("secure", Assert.Single(login.Headers.GetValues("Set-Cookie")).ToLowerInvariant().Split("; "));
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/api/auth/me", Cancel)).StatusCode);
    }

    [Fact]
    public async Task After_sign_out_a_copy_of_the_cookie_no_longer_works()
    {
        var (app, cookie) = await SignedInAsync(postgres);
        await using var _ = app;
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("Cookie", cookie.Split(';')[0]);
        request.Headers.Add("X-TaskBoard", "1");

        var logout = await app.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false }).SendAsync(request, Cancel);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(app, cookie));
    }

    [Fact]
    public async Task A_sign_in_ends_after_15_minutes_without_a_request()
    {
        var (app, cookie) = await SignedInAsync(postgres);
        await using var _ = app;

        app.Clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(app, cookie));
        app.Clock.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(HttpStatusCode.OK, await MeAsync(app, cookie));
        app.Clock.Advance(TimeSpan.FromMinutes(16));
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(app, cookie));
    }

    [Fact]
    public async Task A_sign_in_ends_4_hours_after_it_started_however_busy_it_was()
    {
        var (app, cookie) = await SignedInAsync(postgres);
        await using var _ = app;

        for (var minutes = 10; minutes < 240; minutes += 10)
        {
            app.Clock.Advance(TimeSpan.FromMinutes(10));
            Assert.Equal(HttpStatusCode.OK, await MeAsync(app, cookie));
        }

        app.Clock.Advance(TimeSpan.FromMinutes(11));
        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(app, cookie));
    }

    [Theory]
    [InlineData("Session:IdleTimeout")]
    [InlineData("Session:AbsoluteTimeout")]
    public async Task Both_session_timeouts_are_settings(string setting)
    {
        var (app, cookie) = await SignedInAsync(postgres, settings: new() { [setting] = "00:01:00" });
        await using var _ = app;

        app.Clock.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(HttpStatusCode.Unauthorized, await MeAsync(app, cookie));
    }
}
