using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class SignInReviewTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed class CountingHasher(IPasswordHasher<AppUser> inner) : IPasswordHasher<AppUser>
    {
        public int Verifications;

        public string HashPassword(AppUser user, string password) => inner.HashPassword(user, password);

        public PasswordVerificationResult VerifyHashedPassword(AppUser user, string hashedPassword, string providedPassword)
        {
            Interlocked.Increment(ref Verifications);
            return inner.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }
    }

    private static Task<HttpResponseMessage> SignInAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Ct);

    [Fact]
    public async Task Every_attempt_costs_one_password_check_so_timing_says_nothing()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var counter = new CountingHasher(new PasswordHasher<AppUser>());
        await using var counted = app.WithWebHostBuilder(host => host.ConfigureTestServices(
            services => services.AddSingleton<IPasswordHasher<AppUser>>(counter)));
        var client = counted.CreateClient();
        client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");

        async Task<int> ChecksFor(string email, string password)
        {
            var before = counter.Verifications;
            await SignInAsync(client, email, password);
            return counter.Verifications - before;
        }

        Assert.Equal(1, await ChecksFor("nobody@example.test", "wrong"));
        for (var attempt = 1; attempt <= 6; attempt++) // the fifth locks the account, the sixth finds it locked
        {
            Assert.Equal((attempt, 1), (attempt, await ChecksFor(Clients.Alice, "wrong")));
        }
    }

    [Theory]
    [InlineData("a\0@example.test", "x")]
    [InlineData(Clients.Alice, "a\0b")]
    [InlineData(null, null)]
    public async Task Unusable_input_gets_the_ordinary_refusal(string? email, string? password)
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());

        var response = await SignInAsync(app.ApiClient(), email!, password!);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_failed_sign_in_leaves_the_existing_session_alone()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var client = await app.SignedInAsync(Clients.Alice);

        await SignInAsync(client, Clients.Bob, "wrong");

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/auth/me", Ct)).StatusCode);
    }
}
