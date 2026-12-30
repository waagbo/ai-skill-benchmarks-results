using TaskBoard.Web.Data;
using Microsoft.EntityFrameworkCore;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SessionTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(DateTimeOffset.UtcNow);

    private WebServer ServerWithClock() => new(
        app.ConnectionString,
        builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(_time)));

    private static async Task<HttpStatusCode> WhoAmI(Browser browser) =>
        (await browser.SendAsync(HttpMethod.Get, "api/auth/me")).StatusCode;

    [Fact]
    public async Task A_session_ends_after_15_minutes_without_a_request_and_each_request_renews_it()
    {
        await using var server = ServerWithClock();
        using var browser = await server.SignedInAsync("alice@example.test");

        // 14 minutes twice: the second request is only in time if the first one renewed the session.
        _time.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(HttpStatusCode.OK, await WhoAmI(browser));
        _time.Advance(TimeSpan.FromMinutes(14));
        Assert.Equal(HttpStatusCode.OK, await WhoAmI(browser));

        _time.Advance(TimeSpan.FromMinutes(15));
        Assert.Equal(HttpStatusCode.Unauthorized, await WhoAmI(browser));
    }

    [Fact]
    public async Task A_session_ends_8_hours_after_sign_in_however_active_it_is()
    {
        await using var server = ServerWithClock();
        using var browser = await server.SignedInAsync("alice@example.test");
        var signedIn = _time.GetUtcNow();
        while (_time.GetUtcNow() - signedIn < TimeSpan.FromMinutes((8 * 60) - 10))
        {
            _time.Advance(TimeSpan.FromMinutes(10));
            Assert.Equal(HttpStatusCode.OK, await WhoAmI(browser));
        }

        _time.Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(HttpStatusCode.Unauthorized, await WhoAmI(browser));
    }

    [Fact]
    public async Task Signing_in_clears_away_the_sessions_of_that_user_that_are_over()
    {
        await using var server = ServerWithClock();
        var email = await server.NewUserAsync();
        using var old = await server.SignedInAsync(email);
        _time.Advance(TimeSpan.FromMinutes(15));
        using var live = await server.SignedInAsync(email);

        using var latest = await server.SignedInAsync(email);

        await using var scope = server.Services.CreateAsyncScope();
        var user = (await latest.GetAsync<UserDto>("api/auth/me")).Id;
        var stored = scope.ServiceProvider.GetRequiredService<AppDbContext>().Sessions.Where(s => s.UserId == user);
        Assert.Equal(2, await stored.CountAsync(Cancellation));
        Assert.Equal(HttpStatusCode.OK, await WhoAmI(live));
    }

    [Theory]
    [InlineData("Session:IdleTimeout")]
    [InlineData("Session:AbsoluteTimeout")]
    public async Task Both_session_limits_are_settings(string setting)
    {
        await using var server = new WebServer(app.ConnectionString, builder =>
        {
            builder.UseSetting(setting, "00:01:00");
            builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(_time));
        });
        using var browser = await server.SignedInAsync("alice@example.test");

        _time.Advance(TimeSpan.FromSeconds(59));
        Assert.Equal(HttpStatusCode.OK, await WhoAmI(browser));
        _time.Advance(TimeSpan.FromSeconds(61));

        Assert.Equal(HttpStatusCode.Unauthorized, await WhoAmI(browser));
    }

    [Fact]
    public async Task Signing_out_ends_the_session_of_a_copied_cookie_but_not_the_other_browsers()
    {
        using var first = app.Server.Browser();
        var cookie = SessionCookie(await first.SignInAsync("alice@example.test")).Split(';')[0];
        using var second = await app.Server.SignedInAsync("alice@example.test");
        using var copy = app.Server.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        copy.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await copy.GetAsync("api/auth/me", Cancellation)).StatusCode);

        (await first.SendAsync(HttpMethod.Post, "api/auth/logout")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await copy.GetAsync("api/auth/me", Cancellation)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await WhoAmI(first));
        Assert.Equal(HttpStatusCode.OK, await WhoAmI(second));
    }

    [Fact]
    public async Task The_session_cookie_is_hidden_from_scripts_and_gone_with_the_browser()
    {
        using var browser = app.Server.Browser();

        var cookie = SessionCookie(await browser.SignInAsync("alice@example.test")).ToLowerInvariant();

        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("expires=", cookie);
        Assert.DoesNotContain("max-age=", cookie);
    }

    [Fact]
    public async Task Outside_Development_the_session_cookie_travels_over_HTTPS_only()
    {
        // A user made by the Development server: this one does not seed.
        var email = await app.Server.NewUserAsync();
        await using var server = new WebServer(app.ConnectionString, environment: "Production");
        using var browser = new Browser(server.CreateClient(
            new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") }));

        var cookie = SessionCookie(await browser.SignInAsync(email)).ToLowerInvariant();

        Assert.Contains("secure", cookie);
    }

    private static string SessionCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("TaskBoard.Session="));
}
