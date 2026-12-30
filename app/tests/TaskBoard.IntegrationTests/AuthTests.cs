using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class AuthTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("GET", "/api/boards")]
    [InlineData("GET", "/api/does-not-exist")]
    [InlineData("POST", "/api/auth/logout")]
    public async Task Signed_out_api_calls_are_refused(string method, string path)
    {
        using var client = app.CreateApiClient();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/boards/0b9f3a0e-0000-0000-0000-000000000000")]
    [InlineData("/index.html")]
    public async Task Signed_out_page_requests_redirect_to_sign_in(string path)
    {
        using var client = app.CreateClient();

        var response = await client.GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", response.Headers.Location?.OriginalString);
    }

    [Theory]
    [InlineData("alice@example.test", "Alice Berg")]
    [InlineData("bob@example.test", "Bob Lind")]
    [InlineData("carol@example.test", "Carol Dahl")]
    public async Task A_seeded_user_can_sign_in_and_open_pages(string email, string name)
    {
        using var client = await app.SignInAsync(email);

        var me = await client.GetFromJsonAsync<CurrentUser>("/api/auth/me", Ct);
        var page = await client.GetAsync("/", Ct);

        Assert.Equal(name, me?.Name);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task The_session_cookie_is_http_only_and_same_site()
    {
        using var client = app.CreateApiClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest("alice@example.test", AppFixture.SeedPassword), Ct);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", "Passw0rd!")]
    [InlineData("", "")]
    public async Task A_wrong_email_or_password_is_refused(string email, string password)
    {
        using var client = app.CreateApiClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/logout")]
    public async Task A_write_without_the_csrf_header_is_refused(string path)
    {
        using var signedIn = await app.SignInAsync("alice@example.test");
        signedIn.DefaultRequestHeaders.Remove(ApiHeaders.Csrf);

        var response = await signedIn.PostAsJsonAsync(
            path, new LoginRequest("alice@example.test", AppFixture.SeedPassword), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        using var client = await app.SignInAsync("bob@example.test");

        var logout = await client.PostAsync("/api/auth/logout", null, Ct);
        var me = await client.GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    [Fact]
    public async Task Five_failed_attempts_lock_the_account_for_five_minutes()
    {
        await using var db = await app.CreateDbContextAsync();
        var user = await app.AddUserAsync(db);
        using var client = app.CreateApiClient();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email!, "wrong"), Ct);
        }

        await AssertLockedAsync(db, user, client);
    }

    // Guessing in parallel must not buy more than five tries.
    [Fact]
    public async Task Failed_attempts_sent_at_the_same_time_are_all_counted()
    {
        await using var db = await app.CreateDbContextAsync();
        var user = await app.AddUserAsync(db);
        using var client = app.CreateApiClient();

        await Task.WhenAll(Enumerable.Range(0, 40).Select(attempt =>
            client.PostAsJsonAsync("/api/auth/login", new LoginRequest(user.Email!, $"wrong{attempt}"), Ct)));

        await AssertLockedAsync(db, user, client);
    }

    // A refusal that comes back much sooner for one address than another tells which accounts exist.
    [Fact]
    public async Task Unknown_and_locked_accounts_take_as_long_to_refuse_as_a_wrong_password()
    {
        await using var db = await app.CreateDbContextAsync();
        var open = await app.AddUserAsync(db);
        var locked = await app.AddUserAsync(db);
        await db.Users.Where(u => u.Id == locked.Id).ExecuteUpdateAsync(
            s => s.SetProperty(u => u.LockoutEnd, DateTimeOffset.UtcNow.AddMinutes(5)), Ct);
        using var client = app.CreateApiClient();

        async Task<TimeSpan> RefusalTimeAsync(string email)
        {
            var watch = Stopwatch.StartNew();
            var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong"), Ct);
            watch.Stop();
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            return watch.Elapsed;
        }

        await RefusalTimeAsync("warm-up@example.test");
        List<TimeSpan> wrongPassword = [], unknownAccount = [], lockedAccount = [];
        // Four rounds, so that the open account does not lock while it is measured.
        for (var round = 0; round < 4; round++)
        {
            wrongPassword.Add(await RefusalTimeAsync(open.Email!));
            unknownAccount.Add(await RefusalTimeAsync($"nobody-{round}@example.test"));
            lockedAccount.Add(await RefusalTimeAsync(locked.Email!));
        }

        // The fastest try is the least disturbed by other work. The margin is wide: without the
        // password check the refusal is many times faster.
        Assert.True(unknownAccount.Min() > wrongPassword.Min() / 4,
            $"unknown {unknownAccount.Min()}, wrong password {wrongPassword.Min()}");
        Assert.True(lockedAccount.Min() > wrongPassword.Min() / 4,
            $"locked {lockedAccount.Min()}, wrong password {wrongPassword.Min()}");
    }

    private static async Task AssertLockedAsync(BoardDbContext db, AppUser user, HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(user.Email!, AppFixture.SeedPassword), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var lockedUntil = (await db.Users.AsNoTracking().SingleAsync(u => u.Id == user.Id, Ct)).LockoutEnd;
        Assert.NotNull(lockedUntil);
        Assert.InRange(lockedUntil.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
    }
}
