using TaskBoard.Web.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Identity;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SignInTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_seeded_user_signs_in_and_sees_their_name()
    {
        using var browser = app.Server.Browser();

        var response = await browser.SignInAsync("alice@example.test");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var me = await browser.GetAsync<UserDto>("api/auth/me");
        Assert.Equal("Alice Berg", me.Name);
    }

    [Fact]
    public async Task The_email_address_is_taken_in_any_letter_case()
    {
        using var browser = app.Server.Browser();

        var response = await browser.SignInAsync("ALICE@Example.Test");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_wrong_password_an_unknown_address_and_a_lockout_answer_the_same()
    {
        var locked = await app.Server.NewUserAsync();
        using var browser = app.Server.Browser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await browser.SignInAsync(locked, "wrong");
        }

        var wrong = await Answer(await browser.SignInAsync(await app.Server.NewUserAsync(), "wrong"));
        var unknown = await Answer(await browser.SignInAsync("nobody@example.test"));
        var lockedOut = await Answer(await browser.SignInAsync(locked));

        Assert.Equal((HttpStatusCode.Unauthorized, "The email or password is wrong."), wrong);
        Assert.Equal(wrong, unknown);
        Assert.Equal(wrong, lockedOut);

        static async Task<(HttpStatusCode, string?)> Answer(HttpResponseMessage response)
        {
            var body = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            return (response.StatusCode, body.GetProperty("detail").GetString());
        }
    }

    [Fact]
    public async Task Four_wrong_passwords_do_not_lock_the_account()
    {
        var email = await app.Server.NewUserAsync();
        using var browser = app.Server.Browser();
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await browser.SignInAsync(email, "wrong");
        }

        Assert.Equal(HttpStatusCode.OK, (await browser.SignInAsync(email)).StatusCode);
    }

    [Fact]
    public async Task The_number_of_wrong_passwords_that_locks_is_a_setting()
    {
        await using var server = new WebServer(
            app.ConnectionString, builder => builder.UseSetting("Lockout:MaxFailedAttempts", "2"));
        var email = await server.NewUserAsync();
        using var browser = server.Browser();

        await browser.SignInAsync(email, "wrong");
        await browser.SignInAsync(email, "wrong");

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SignInAsync(email)).StatusCode);
    }

    [Fact]
    public async Task A_lockout_ends_after_its_time()
    {
        await using var server = new WebServer(
            app.ConnectionString, builder => builder.UseSetting("Lockout:Duration", "00:00:02"));
        var email = await server.NewUserAsync();
        using var browser = server.Browser();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await browser.SignInAsync(email, "wrong");
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SignInAsync(email)).StatusCode);

        await Task.Delay(TimeSpan.FromSeconds(3), Cancellation);

        Assert.Equal(HttpStatusCode.OK, (await browser.SignInAsync(email)).StatusCode);
    }

    [Fact]
    public async Task Guesses_sent_at_the_same_time_lock_the_account()
    {
        var email = await app.Server.NewUserAsync();
        var browsers = Enumerable.Range(0, 5).Select(_ => app.Server.Browser()).ToList();

        await Task.WhenAll(browsers.Select(browser => browser.SignInAsync(email, "wrong")));

        using var next = app.Server.Browser();
        Assert.Equal(HttpStatusCode.Unauthorized, (await next.SignInAsync(email)).StatusCode);
        browsers.ForEach(browser => browser.Dispose());
    }

    [Fact]
    public async Task An_address_that_the_database_cannot_hold_is_refused_like_any_other()
    {
        using var browser = app.Server.Browser();

        var response = await browser.SignInAsync("alice\0@example.test");

        Assert.Equal((HttpStatusCode.Unauthorized, ErrorCodes.InvalidLogin), await response.RefusalAsync());
    }

    // The delay of an answer must not tell who has an account, the guess that locks it included.
    [Fact]
    public async Task Every_refused_sign_in_does_the_work_of_one_password_check()
    {
        var hasher = new CountingHasher();
        await using var server = new WebServer(app.ConnectionString, builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IPasswordHasher<AppUser>>(hasher)));
        var email = await server.NewUserAsync();
        using var browser = server.Browser();
        var work = new List<int>();

        // Six wrong passwords, the fifth of which locks, and an address that no one has.
        foreach (var address in Enumerable.Repeat(email, 6).Append("nobody@example.test"))
        {
            var before = hasher.Runs;
            await browser.SignInAsync(address, "wrong");
            work.Add(hasher.Runs - before);
        }

        Assert.Equal([1, 1, 1, 1, 1, 1, 1], work);
    }

    private sealed class CountingHasher : IPasswordHasher<AppUser>
    {
        private readonly PasswordHasher<AppUser> _real = new();
        private int _runs;

        public int Runs => _runs;

        public string HashPassword(AppUser user, string password)
        {
            Interlocked.Increment(ref _runs);
            return _real.HashPassword(user, password);
        }

        public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashed, string provided)
        {
            Interlocked.Increment(ref _runs);
            return _real.VerifyHashedPassword(user, hashed, provided);
        }
    }

    [Fact]
    public async Task The_anti_forgery_token_says_whom_it_is_for()
    {
        using var browser = app.Server.Browser();
        var nobody = await browser.GetAsync<AntiforgeryDto>("api/auth/antiforgery");
        (await browser.SignInAsync("alice@example.test")).EnsureSuccessStatusCode();

        var alice = await browser.GetAsync<AntiforgeryDto>("api/auth/antiforgery");

        Assert.Null(nobody.UserId);
        Assert.Equal((await browser.GetAsync<UserDto>("api/auth/me")).Id, alice.UserId);
    }

    [Fact]
    public async Task Sign_in_without_the_anti_forgery_token_is_refused()
    {
        using var http = app.Server.CreateClient();

        var response = await http.PostAsJsonAsync(
            "api/auth/login", new LoginRequest("alice@example.test", Browser.Password), Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("api/auth/me", Cancellation)).StatusCode);
    }

    [Fact]
    public async Task A_change_without_the_anti_forgery_token_is_refused()
    {
        using var browser = await app.Server.SignedInAsync("alice@example.test");

        var response = await browser.Http.PostAsync("api/auth/logout", null, Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await browser.GetAsync<UserDto>("api/auth/me");
    }
}
