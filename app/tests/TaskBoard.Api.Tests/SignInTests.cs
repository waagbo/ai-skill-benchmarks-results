using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Features.Users;

namespace TaskBoard.Api.Tests;

public sealed class SignInTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Problem(string Detail);

    [Theory]
    [InlineData("alice@example.test", "Alice Berg")]
    [InlineData("bob@example.test", "Bob Lind")]
    [InlineData("carol@example.test", "Carol Dahl")]
    public async Task A_seeded_user_signs_in_and_is_recognised(string email, string name)
    {
        var client = await app.SignedInClientAsync(email);

        var me = await client.GetFromJsonAsync<CurrentUser>("/api/session", Ct);

        Assert.Equal(name, me!.Name);
        Assert.Equal(email, me.Email);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var client = await app.SignedInClientAsync("alice@example.test");

        var signOut = await client.PostAsync("/api/session/sign-out", null, Ct);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/session", Ct)).StatusCode);
    }

    [Fact]
    public async Task Wrong_password_unknown_email_and_locked_sign_in_give_the_same_answer()
    {
        var email = await app.CreateUserAsync();
        var client = app.CreateClient();

        var wrongPassword = await FailureAsync(client, email, "wrong");
        var unknownEmail = await FailureAsync(client, "nobody@example.test", ClientExtensions.SeedPassword);
        for (var attempt = 2; attempt <= 5; attempt++)
        {
            await FailureAsync(client, email, "wrong");
        }

        var locked = await FailureAsync(client, email, ClientExtensions.SeedPassword);

        Assert.Equal(wrongPassword, unknownEmail);
        Assert.Equal(wrongPassword, locked);
    }

    [Fact]
    public async Task Four_wrong_passwords_do_not_lock_sign_in()
    {
        var email = await app.CreateUserAsync();
        var client = app.CreateClient();
        for (var attempt = 1; attempt <= 4; attempt++)
        {
            await FailureAsync(client, email, "wrong");
        }

        var response = await client.SignInAsync(email, ClientExtensions.SeedPassword);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(4, HttpStatusCode.OK)]
    [InlineData(5, HttpStatusCode.Unauthorized)]
    [InlineData(40, HttpStatusCode.Unauthorized)]
    public async Task Wrong_passwords_sent_at_the_same_time_are_each_counted(int guesses, HttpStatusCode thenTheRightOne)
    {
        var email = await app.CreateUserAsync();
        var clients = new List<HttpClient>();
        for (var guess = 0; guess < guesses; guess++)
        {
            var client = app.CreateClient();
            await client.UseFreshAntiforgeryTokenAsync();
            clients.Add(client);
        }

        var answers = await Task.WhenAll(clients.Select(client =>
            client.PostAsJsonAsync("/api/session/sign-in", new SignInRequest(email, "wrong"), Ct)));
        var right = await app.CreateClient().SignInAsync(email, ClientExtensions.SeedPassword);

        Assert.All(answers, answer => Assert.Equal(HttpStatusCode.Unauthorized, answer.StatusCode));
        Assert.Equal(thenTheRightOne, right.StatusCode);
    }

    [Fact]
    public async Task An_email_that_can_t_be_looked_up_fails_like_any_other()
    {
        var client = app.CreateClient();

        var unknownEmail = await FailureAsync(client, "nobody@example.test", ClientExtensions.SeedPassword);
        var unreadable = await FailureAsync(client, "alice\0@example.test", ClientExtensions.SeedPassword);

        Assert.Equal(unknownEmail, unreadable);
    }

    // Hashing is nearly all the time a sign-in takes, so a failure that skips it can be told apart by its speed.
    [Fact]
    public async Task Every_way_of_failing_does_the_work_of_checking_one_password()
    {
        var email = await app.CreateUserAsync();
        var hasher = new CountingHasher();
        await using var counted = app.WithWebHostBuilder(builder => builder.ConfigureTestServices(
            services => services.AddSingleton<IPasswordHasher<User>>(hasher)));
        var client = counted.CreateClient();
        (string Email, string Password)[] attempts =
        [
            ("nobody@example.test", ClientExtensions.SeedPassword),
            ("alice\0@example.test", ClientExtensions.SeedPassword),
            .. Enumerable.Repeat((email, "wrong"), 5), // The fifth locks sign-in.
            (email, ClientExtensions.SeedPassword),
            (email, "wrong"),
        ];

        var hashes = new List<int>();
        foreach (var attempt in attempts)
        {
            var before = hasher.Count;
            await FailureAsync(client, attempt.Email, attempt.Password);
            hashes.Add(hasher.Count - before);
        }

        Assert.Equal(Enumerable.Repeat(1, attempts.Length), hashes);
    }

    private sealed class CountingHasher : IPasswordHasher<User>
    {
        private readonly PasswordHasher<User> hasher = new();

        public int Count { get; private set; }

        public string HashPassword(User user, string password)
        {
            Count++;
            return hasher.HashPassword(user, password);
        }

        public PasswordVerificationResult VerifyHashedPassword(User user, string hashedPassword, string providedPassword)
        {
            Count++;
            return hasher.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    private static async Task<(HttpStatusCode, string)> FailureAsync(HttpClient client, string email, string password)
    {
        var response = await client.SignInAsync(email, password);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies)
            && cookies.Any(cookie => cookie.StartsWith("taskboard.session=", StringComparison.Ordinal)));
        return (response.StatusCode, (await response.Content.ReadFromJsonAsync<Problem>(Ct))!.Detail);
    }
}
