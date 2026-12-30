using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.IntegrationTests;

public sealed class AuthTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/sign-out")]
    [InlineData("GET", "/api/no-such-thing")]
    public async Task Api_calls_without_a_session_get_401(string method, string url)
    {
        using var client = app.Client();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_email_and_wrong_password_give_the_same_error()
    {
        using var client = app.Client();

        var wrongEmail = await client.SignInAsync("nobody@example.test");
        var wrongPassword = await client.SignInAsync(Api.Alice, "not the password");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongEmail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(await Detail(wrongEmail), await Detail(wrongPassword));
    }

    [Fact]
    public async Task Signing_in_starts_a_session_with_a_strict_http_only_cookie()
    {
        using var client = app.Client();

        var response = await client.SignInAsync(Api.Alice);

        response.EnsureSuccessStatusCode();
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("Alice Berg", await client.GetStringAsync("/api/auth/me", Ct));
    }

    [Fact]
    public async Task A_copied_cookie_stops_working_after_sign_out()
    {
        var cookies = new CookieContainer();
        using var client = app.Client(cookies);
        (await client.SignInAsync(Api.Alice)).EnsureSuccessStatusCode();
        var stolen = new CookieContainer();
        foreach (Cookie cookie in cookies.GetCookies(app.BaseAddress))
        {
            stolen.Add(app.BaseAddress, new Cookie(cookie.Name, cookie.Value));
        }

        (await client.PostAsync("/api/auth/sign-out", null, Ct)).EnsureSuccessStatusCode();

        using var thief = app.Client(stolen);
        Assert.Equal(HttpStatusCode.Unauthorized, (await thief.GetAsync("/api/auth/me", Ct)).StatusCode);
    }

    [Fact]
    public async Task Changes_without_the_request_header_or_from_another_origin_are_refused()
    {
        using var client = await app.SignedInAsync(Api.Alice);
        using var foreign = new HttpRequestMessage(HttpMethod.Post, "/api/auth/sign-out");
        foreign.Headers.Add("Origin", "http://evil.example");

        Assert.Equal(HttpStatusCode.Forbidden, (await client.SendAsync(foreign, Ct)).StatusCode);
        client.DefaultRequestHeaders.Remove("X-TaskBoard");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.PostAsync("/api/auth/sign-out", null, Ct)).StatusCode);
    }

    [Fact]
    public async Task Parallel_guesses_lock_the_account_and_the_lock_looks_like_a_wrong_password()
    {
        using var client = app.Client();
        try
        {
            await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => client.SignInAsync(Api.Carol, "guess")));

            var locked = await client.SignInAsync(Api.Carol);
            var unknown = await client.SignInAsync("nobody@example.test");

            Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
            Assert.Equal(await Detail(unknown), await Detail(locked));
        }
        finally
        {
            await app.UnlockAsync(Api.Carol);
        }
    }

    [Fact]
    public async Task Pages_carry_security_headers()
    {
        using var client = app.Client();

        var response = await client.GetAsync("/", Ct);

        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    private static async Task<string?> Detail(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>(Ct))?.Detail;

    private sealed record Problem(string? Detail);
}
