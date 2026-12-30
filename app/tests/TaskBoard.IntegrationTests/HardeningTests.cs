using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class HardeningTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<BoardApp> StartAsync(string environment = "Development") =>
        new(await postgres.CreateDatabaseAsync(), environment);

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

    [Fact]
    public async Task Five_failures_lock_the_account_for_five_minutes_without_saying_so()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient();
        var wrong = await SignInAsync(client, Clients.Alice, "wrong");
        for (var i = 0; i < 4; i++)
        {
            await SignInAsync(client, Clients.Alice, "wrong");
        }

        var locked = await SignInAsync(client, Clients.Alice, Clients.Password);

        Assert.Equal(wrong.StatusCode, locked.StatusCode);
        Assert.Equal(await Detail(wrong), await Detail(locked));
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var alice = await db.Users.SingleAsync(u => u.Email == Clients.Alice, Ct);
        Assert.InRange(alice.LockoutEnd!.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));

        alice.LockoutEnd = DateTimeOffset.UtcNow.AddSeconds(-1);
        await db.SaveChangesAsync(Ct);
        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(client, Clients.Alice, Clients.Password)).StatusCode);

        static async Task<string?> Detail(HttpResponseMessage response) =>
            (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(Ct)).GetProperty("detail").GetString();
    }

    [Fact]
    public async Task Guesses_sent_at_the_same_time_all_count_towards_the_lock()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SignInAsync(client, Clients.Alice, "wrong")));

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(client, Clients.Alice, Clients.Password)).StatusCode);
    }

    [Fact]
    public async Task An_address_gets_100_sign_in_attempts_a_minute()
    {
        await using var app = await StartAsync();
        var client = app.ApiClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 101)
            .Select(i => SignInAsync(client, $"nobody{i}@example.test", "wrong")));

        Assert.Equal(100, responses.Count(r => r.StatusCode == HttpStatusCode.Unauthorized));
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.TooManyRequests));
    }

    [Fact]
    public async Task State_changing_requests_need_the_custom_header()
    {
        await using var app = await StartAsync();
        var client = await app.SignedInAsync(Clients.Alice);
        client.DefaultRequestHeaders.Remove(ApiHeaders.Csrf);

        Assert.Equal(HttpStatusCode.BadRequest, (await SignInAsync(client, Clients.Alice, Clients.Password)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/api/auth/logout", null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Cross_origin_access_is_not_enabled()
    {
        await using var app = await StartAsync();
        using var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/auth/login");
        preflight.Headers.Add("Origin", "https://elsewhere.example");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", ApiHeaders.Csrf);

        var response = await app.CreateClient().SendAsync(preflight, Ct);

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(response.Headers.Contains("Access-Control-Allow-Headers"));
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/api/auth/me")]
    public async Task Responses_carry_security_headers(string url)
    {
        await using var app = await StartAsync();

        var response = await app.CreateClient().GetAsync(url, Ct);

        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval';", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
        Assert.Equal("no-referrer", Assert.Single(response.Headers.GetValues("Referrer-Policy")));
    }

    [Fact]
    public async Task Outside_development_the_cookie_is_secure_and_host_bound_and_hsts_is_on()
    {
        await using var app = await StartAsync("Production");
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var user = new AppUser { UserName = Clients.Alice, Email = Clients.Alice, DisplayName = "Alice Berg" };
            Assert.True((await users.CreateAsync(user, Clients.Password)).Succeeded);
        }

        var client = app.ApiClient();
        client.BaseAddress = new Uri("https://taskboard.example");

        var response = await SignInAsync(client, Clients.Alice, Clients.Password);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.StartsWith("__Host-taskboard=", cookie);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }
}
