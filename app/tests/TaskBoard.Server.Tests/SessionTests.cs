using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Tests;

public class SessionTests(Postgres postgres)
{
    private const string Alice = "alice@example.test";
    private const string Password = "Passw0rd!";

    private TestApp App() => new(postgres.NewDatabase());

    [Fact]
    public async Task A_user_signs_in_with_email_and_password()
    {
        await using var app = App();
        var browser = app.NewBrowser();

        var user = await browser.SignIn(Alice, Password).Read<UserDto>();

        Assert.Equal("Alice Berg", user.Name);
        Assert.Equal("Alice Berg", (await browser.Get("/api/session").Read<UserDto>()).Name);
    }

    [Fact]
    public async Task A_wrong_password_an_unknown_email_and_a_locked_account_give_the_same_message()
    {
        await using var app = App();
        var browser = app.NewBrowser();

        var wrong = await browser.SignIn(Alice, "nope").Refused(HttpStatusCode.Unauthorized);
        var unknown = await browser.SignIn("nobody@example.test", Password).Refused(HttpStatusCode.Unauthorized);
        for (var i = 0; i < 4; i++)
        {
            await browser.SignIn(Alice, "nope");
        }

        var locked = await browser.SignIn(Alice, Password).Refused(HttpStatusCode.Unauthorized);

        Assert.Contains("lock", wrong);
        Assert.Equal(wrong, unknown);
        Assert.Equal(wrong, locked);
    }

    /// <summary>Counts the slow part of checking a password.</summary>
    private sealed class CountingHasher : PasswordHasher<User>
    {
        public static int Work;

        public override string HashPassword(User user, string password)
        {
            Interlocked.Increment(ref Work);
            return base.HashPassword(user, password);
        }

        public override PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref Work);
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    [Fact]
    public async Task Every_refused_sign_in_costs_the_same_so_that_timing_tells_nothing()
    {
        await using var app = App();
        await using var counting = app.WithWebHostBuilder(host =>
            host.ConfigureServices(services => services.AddScoped<IPasswordHasher<User>, CountingHasher>()));
        var browser = new Browser(counting.CreateClient());
        for (var i = 0; i < 5; i++)
        {
            await browser.SignIn(Alice, "nope");
        }

        async Task<int> Cost(string email)
        {
            var before = CountingHasher.Work;
            await browser.SignIn(email, "nope").Refused(HttpStatusCode.Unauthorized);
            return CountingHasher.Work - before;
        }

        var locked = await Cost(Alice);
        var unknown = await Cost("nobody@example.test");
        var wrong = await Cost("bob@example.test");

        Assert.Equal((1, 1, 1), (locked, unknown, wrong));
    }

    [Fact]
    public async Task Five_failures_lock_an_account_for_five_minutes()
    {
        await using var app = App();

        var lockout = app.Services.GetRequiredService<IOptions<IdentityOptions>>().Value.Lockout;

        Assert.Equal(5, lockout.MaxFailedAccessAttempts);
        Assert.Equal(TimeSpan.FromMinutes(5), lockout.DefaultLockoutTimeSpan);
    }

    [Fact]
    public async Task A_locked_account_opens_again_when_the_lock_has_run_out()
    {
        // Identity reads the real clock for lockouts, so the lock is made short instead.
        await using var app = new TestApp(postgres.NewDatabase()) { Settings = { ["Lockout:Minutes"] = "0.05" } };
        var browser = app.NewBrowser();
        for (var i = 0; i < 5; i++)
        {
            await browser.SignIn(Alice, "nope");
        }

        await browser.SignIn(Alice, Password).Refused(HttpStatusCode.Unauthorized);
        await Task.Delay(TimeSpan.FromSeconds(3.5), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, (await browser.SignIn(Alice, Password)).StatusCode);
    }

    [Fact]
    public async Task Guesses_sent_at_the_same_time_still_lock_the_account()
    {
        await using var app = App();
        var browsers = Enumerable.Range(0, 12).Select(_ => app.NewBrowser()).ToList();

        await Task.WhenAll(browsers.Select(b => b.SignIn(Alice, "nope")));

        await app.NewBrowser().SignIn(Alice, Password).Refused(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task The_session_cookie_is_hidden_from_scripts_stays_on_the_site_and_ends_with_the_browser()
    {
        await using var app = App();

        var response = await app.NewBrowser().SignIn(Alice, Password);

        var cookie = response.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("taskboard.session=")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("expires=", cookie);
        Assert.DoesNotContain("max-age=", cookie);
    }

    [Fact]
    public async Task Sign_out_ends_the_session_even_for_a_copy_of_the_cookie()
    {
        await using var app = App();
        var browser = app.NewBrowser();
        var signIn = await browser.SignIn(Alice, Password);
        var copy = signIn.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("taskboard.session=")).Split(';')[0];

        Assert.Equal(HttpStatusCode.NoContent, (await browser.Delete("/api/session")).StatusCode);

        await browser.Get("/api/session").Refused(HttpStatusCode.Unauthorized);
        var thief = app.CreateClient(new() { HandleCookies = false });
        thief.DefaultRequestHeaders.Add("Cookie", copy);
        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync("/api/session", TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task A_session_ends_after_fourteen_days_without_use()
    {
        await using var app = App();
        var browser = await app.SignedIn();

        app.Clock.Advance(TimeSpan.FromDays(6));
        await browser.Get("/api/session").Read<UserDto>();
        app.Clock.Advance(TimeSpan.FromDays(13));
        await browser.Get("/api/session").Read<UserDto>();
        app.Clock.Advance(TimeSpan.FromDays(14) + TimeSpan.FromMinutes(1));

        await browser.Get("/api/session").Refused(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_change_without_the_antiforgery_token_is_refused()
    {
        await using var app = App();
        var browser = await app.SignedIn();

        var response = await browser.Http.DeleteAsync("/api/session", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await browser.Get("/api/session").Read<UserDto>();
    }

    [Fact]
    public async Task Every_api_endpoint_except_sign_in_and_its_token_refuses_a_signed_out_caller()
    {
        await using var app = App();
        var anonymous = app.NewBrowser();
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText!.StartsWith("/api"))
            .SelectMany(e => e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods.Select(m => (Method: m, Route: e))
                ?? [(Method: "GET", Route: e)])
            .ToList();
        var open = new List<string>();

        foreach (var (method, route) in endpoints)
        {
            var url = System.Text.RegularExpressions.Regex.Replace(route.RoutePattern.RawText!, "\\{[^}]+\\}", Guid.NewGuid().ToString());
            var response = await anonymous.Send(new HttpMethod(method), url, method == "GET" ? null : new { });
            if (route.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            {
                open.Add($"{method} {route.RoutePattern.RawText}");
            }
            else
            {
                Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{method} {url}: {(int)response.StatusCode}");
            }
        }

        Assert.Equal(["GET /api/antiforgery", "POST /api/session"], open.Order());
        await anonymous.Get("/api/no-such-thing").Refused(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/api/antiforgery")]
    public async Task Every_answer_tells_the_browser_to_protect_its_reader(string url)
    {
        await using var app = App();

        var response = await app.NewBrowser().Get(url);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.DoesNotContain("'unsafe-eval'", policy);
        Assert.Equal(url != "/", response.Headers.CacheControl?.NoStore ?? false);
    }

    [Fact]
    public async Task Outside_development_the_cookie_needs_https_the_site_demands_it_and_nothing_is_seeded()
    {
        await using var app = new TestApp(postgres.NewDatabase(), "Production");
        var browser = app.NewBrowser("https://taskboard.example");

        var token = await browser.Get("/api/antiforgery");
        var signIn = await browser.SignIn(Alice, Password);

        Assert.Contains(token.Headers.GetValues("Set-Cookie"), c => c.Contains("secure", StringComparison.OrdinalIgnoreCase));
        Assert.True(token.Headers.Contains("Strict-Transport-Security"));
        Assert.Equal(HttpStatusCode.Unauthorized, signIn.StatusCode);
    }
}
