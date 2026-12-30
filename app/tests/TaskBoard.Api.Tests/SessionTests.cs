using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests;

public sealed class SessionTests(SeededTaskBoardApp app) : IClassFixture<SeededTaskBoardApp>
{
    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("alice@example.test", "Alice Berg")]
    [InlineData("bob@example.test", "Bob Lind")]
    [InlineData("carol@example.test", "Carol Dahl")]
    public async Task A_seeded_User_signs_in_with_email_and_password(string email, string name)
    {
        var browser = app.CreateBrowser();

        var signIn = await browser.PostAsJsonAsync("/api/session", new SignInRequest(email, "Passw0rd!"), cancel);

        Assert.Equal(HttpStatusCode.OK, signIn.StatusCode);
        var user = await browser.GetFromJsonAsync<UserDto>("/api/session", cancel);
        Assert.Equal((email, name), (user!.Email, user.Name));
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_email_get_the_same_answer()
    {
        var browser = app.CreateBrowser();

        var wrongPassword = await TrySignIn(browser, "carol@example.test", "not-the-password");
        var unknownEmail = await TrySignIn(browser, "nobody@example.test", "Passw0rd!");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.Status);
        Assert.Equal(wrongPassword, unknownEmail);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/session", cancel)).StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"email":null,"password":null}""")]
    public async Task A_request_with_missing_fields_is_refused_as_a_bad_request(string json)
    {
        var response = await app.CreateBrowser()
            .PostAsync("/api/session", new StringContent(json, Encoding.UTF8, "application/json"), cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Repeated_failures_lock_sign_in_for_a_while_without_saying_so()
    {
        var browser = app.CreateBrowser();
        var user = await app.CreateUserAsync("Locked Out");
        var first = await TrySignIn(browser, user.Email, "not-the-password");
        for (var i = 0; i < 4; i++)
            await TrySignIn(browser, user.Email, "not-the-password");

        var rightPasswordAfterwards = await TrySignIn(browser, user.Email, "Passw0rd!");

        Assert.Equal(first, rightPasswordAfterwards);
    }

    [Fact]
    public async Task Failures_at_the_same_moment_lock_sign_in_too()
    {
        var browser = app.CreateBrowser();
        var user = await app.CreateUserAsync("Guessed At");

        var guesses = await Task.WhenAll(
            Enumerable.Range(1, 20).Select(n => TrySignIn(browser, user.Email, $"guess-{n}")));
        var rightPasswordAfterwards = await TrySignIn(browser, user.Email, "Passw0rd!");

        Assert.All(guesses, guess => Assert.Equal(HttpStatusCode.Unauthorized, guess.Status));
        Assert.Equal(HttpStatusCode.Unauthorized, rightPasswordAfterwards.Status);
    }

    [Fact]
    public async Task A_refusal_takes_no_less_time_for_an_unknown_email_or_a_locked_out_User()
    {
        var browser = app.CreateBrowser();
        var known = await app.CreateUserAsync("Known");
        var locked = await app.CreateUserAsync("Locked");
        for (var i = 0; i < 5; i++)
            await TrySignIn(browser, locked.Email, "not-the-password");

        var wrongPassword = await QuickestRefusalAsync(browser, known.Email);
        var unknownEmail = await QuickestRefusalAsync(browser, "nobody@example.test");
        var lockedOut = await QuickestRefusalAsync(browser, locked.Email);

        // Checking a password is deliberately slow, so leaving it out shows: a few milliseconds against many.
        Assert.True(unknownEmail > wrongPassword / 2, $"unknown {unknownEmail}, wrong password {wrongPassword}");
        Assert.True(lockedOut > wrongPassword / 2, $"locked out {lockedOut}, wrong password {wrongPassword}");
    }

    /// <summary>The quickest of three, which other work on the machine slows the least. Three do not lock anyone.</summary>
    private async Task<TimeSpan> QuickestRefusalAsync(HttpClient browser, string email)
    {
        var quickest = TimeSpan.MaxValue;
        for (var i = 0; i < 3; i++)
        {
            var clock = Stopwatch.StartNew();
            await TrySignIn(browser, email, "not-the-password");
            quickest = clock.Elapsed < quickest ? clock.Elapsed : quickest;
        }

        return quickest;
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var browser = await app.SignInAsync("alice@example.test");

        var signOut = await browser.DeleteAsync("/api/session", cancel);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/session", cancel)).StatusCode);
    }

    [Fact]
    public async Task In_Development_the_cookie_also_works_over_http()
    {
        var response = await app.CreateBrowser("http://localhost")
            .PostAsJsonAsync("/api/session", new SignInRequest("bob@example.test", "Passw0rd!"), cancel);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("; httponly", cookie);
        Assert.DoesNotContain("; secure", cookie);
    }

    private async Task<(HttpStatusCode Status, string Body)> TrySignIn(HttpClient browser, string email, string password)
    {
        var response = await browser.PostAsJsonAsync("/api/session", new SignInRequest(email, password), cancel);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(cancel));
    }
}
