using System.Net;
using System.Net.Http.Json;
using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Api.Tests.Auth;

public sealed class SignInTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_seeded_user_can_sign_in_and_is_then_known()
    {
        var session = app.NewSession();

        var response = await session.SignInAsync(Seed.Alice);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await session.GetAsync<CurrentUser>("/api/auth/me");
        Assert.Equal("Alice Berg", me.Name);
        Assert.Equal(Seed.Alice, me.Email);
    }

    [Fact]
    public async Task A_signed_out_caller_is_refused()
    {
        var session = app.NewSession();

        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.PostAsync("/api/auth/logout")).StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var session = await app.SignInAsync(Seed.Bob);

        var response = await session.PostAsync("/api/auth/logout");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await session.GetAsync("/api/auth/me")).StatusCode);
    }

    [Theory]
    [InlineData(Seed.Alice, "wrong")]
    [InlineData("nobody@example.test", Seed.Password)]
    [InlineData("", "")]
    [InlineData(null, null)]
    public async Task A_failed_sign_in_gives_the_same_answer_whatever_the_reason(string? email, string? password)
    {
        var response = await app.NewSession().PostAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("http://localhost", false)]
    [InlineData("https://localhost", true)]
    public async Task The_session_cookie_is_protected(string baseAddress, bool secure)
    {
        var response = await app.NewSession(baseAddress).SignInAsync(Seed.Alice);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(".AspNetCore.Identity"))
            .ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Equal(secure, cookie.Contains("; secure"));
        Assert.DoesNotContain("expires=", cookie);
    }

    [Theory]
    [InlineData("/api/auth/login")]
    [InlineData("/api/auth/logout")]
    public async Task A_write_without_an_antiforgery_token_is_refused(string url)
    {
        var session = await app.SignInAsync(Seed.Alice);

        var response = await session.Http.PostAsJsonAsync(url, new LoginRequest(Seed.Alice, Seed.Password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await session.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task An_unknown_api_address_is_not_answered_with_the_page()
    {
        var session = await app.SignInAsync(Seed.Alice);

        Assert.Equal(HttpStatusCode.NotFound, (await session.GetAsync("/api/no-such-thing")).StatusCode);
    }
}

public sealed class LockoutTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Repeated_wrong_passwords_lock_the_user_out_without_saying_so()
    {
        var session = app.NewSession();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await session.SignInAsync(Seed.Carol, "wrong");
        }

        var response = await session.SignInAsync(Seed.Carol, Seed.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }
}
