using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Auth;

public class SignInTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_seeded_user_signs_in_and_is_known_to_the_server()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        var me = await alice.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser);

        Assert.Equal(SeedUsers.Alice, me!.Email);
        Assert.Equal("Alice Berg", me.DisplayName);
    }

    [Fact]
    public async Task The_sign_in_cookie_is_a_session_cookie_http_only_strict_and_not_secure_over_plain_http()
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.PostAsync(ApiRoutes.SignIn, new SignInRequest(SeedUsers.Alice, SeedUsers.Password));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.Contains("Identity.Application"))
            .ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("secure", cookie);
        // Without either of these the browser drops the cookie when it closes.
        Assert.DoesNotContain("expires=", cookie);
        Assert.DoesNotContain("max-age=", cookie);
    }

    [Theory]
    [InlineData(SeedUsers.Alice, "wrong-password")]
    [InlineData("nobody@example.test", SeedUsers.Password)]
    [InlineData("", "")]
    public async Task A_failed_sign_in_answers_the_same_whatever_was_wrong(string email, string password)
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.PostAsync(ApiRoutes.SignIn, new SignInRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync(Cancel));
        using var after = await visitor.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Five_failed_sign_ins_lock_the_user_and_the_refusal_looks_like_any_other()
    {
        using var visitor = app.NewBrowser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var wrong = await SignInAsync(visitor, SeedUsers.Carol, "wrong-password");
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        using var locked = await SignInAsync(visitor, SeedUsers.Carol, SeedUsers.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
        Assert.Empty(await locked.Content.ReadAsStringAsync(Cancel));
    }

    [Fact]
    public async Task Four_failed_sign_ins_do_not_lock_and_signing_in_starts_the_count_again()
    {
        using var visitor = app.NewBrowser();
        for (var round = 0; round < 2; round++)
        {
            for (var attempt = 0; attempt < 4; attempt++)
            {
                using var wrong = await SignInAsync(visitor, SeedUsers.Alice, "wrong-password");
            }

            using var right = await SignInAsync(visitor, SeedUsers.Alice, SeedUsers.Password);
            Assert.Equal(HttpStatusCode.NoContent, right.StatusCode);
        }
    }

    [Fact]
    public async Task Failed_sign_ins_sent_at_the_same_time_are_all_counted()
    {
        using var visitor = app.NewBrowser();
        // Gets the anti-forgery cookie first, so that the parallel requests do not replace each other's.
        using var first = await visitor.GetAsync(ApiRoutes.AntiforgeryToken);
        var guesses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => SignInAsync(visitor, SeedUsers.Bob, "wrong-password")));
        Assert.All(guesses, guess => Assert.Equal(HttpStatusCode.Unauthorized, guess.StatusCode));

        using var locked = await SignInAsync(visitor, SeedUsers.Bob, SeedUsers.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, locked.StatusCode);
    }

    private static Task<HttpResponseMessage> SignInAsync(Browser browser, string email, string password) =>
        browser.PostAsync(ApiRoutes.SignIn, new SignInRequest(email, password));

    [Fact]
    public async Task Sign_in_without_an_anti_forgery_token_is_refused()
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.Http.PostAsJsonAsync(
            ApiRoutes.SignIn, new SignInRequest(SeedUsers.Alice, SeedUsers.Password), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var after = await visitor.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task After_signing_out_the_user_is_a_visitor_again()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        using var response = await alice.PostAsync(ApiRoutes.SignOut);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using var after = await alice.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task A_copied_cookie_stops_working_after_sign_out()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);
        using var thief = alice.Copy();

        using var before = await thief.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);

        using var signOut = await alice.PostAsync(ApiRoutes.SignOut);
        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);

        using var after = await thief.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
    }

    [Fact]
    public async Task Sign_out_without_an_anti_forgery_token_is_refused()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        using var response = await alice.Http.PostAsync(ApiRoutes.SignOut, null, Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var after = await alice.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }
}
