using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public class SignInRefusalTests(PostgresServer postgres)
{
    private const string Refusal = "Sign-in failed. Check your email address and password. 5 wrong passwords lock sign-in for 5 minutes.";

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static async Task<HttpResponseMessage> SignInAsync(TestApp app, string email, string password) =>
        await app.Browser().PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password), Cancel);

    private static async Task AssertRefusedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(new ErrorDto("sign_in_failed", Refusal), await response.Content.ReadFromJsonAsync<ErrorDto>(Cancel));
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    private async Task<TestApp> AppWithAliceAsync(Dictionary<string, string?>? settings = null)
    {
        var app = new TestApp(postgres, settings: settings);
        await app.CreateUserAsync("alice@example.test", "Alice Berg");
        return app;
    }

    [Theory]
    [InlineData("alice@example.test", "wrong")]
    [InlineData("nobody@example.test", TestApp.Password)]
    [InlineData("alice@example.test\0", TestApp.Password)]
    [InlineData("", "")]
    public async Task Every_failed_sign_in_says_the_same(string email, string password)
    {
        await using var app = await AppWithAliceAsync();

        await AssertRefusedAsync(await SignInAsync(app, email, password));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_sign_in()
    {
        await using var app = await AppWithAliceAsync();
        for (var i = 0; i < 4; i++)
        {
            await SignInAsync(app, "alice@example.test", "wrong");
        }

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app, "alice@example.test", TestApp.Password)).StatusCode);

        for (var i = 0; i < 5; i++)
        {
            await SignInAsync(app, "alice@example.test", "wrong");
        }

        await AssertRefusedAsync(await SignInAsync(app, "alice@example.test", TestApp.Password));
    }

    [Fact]
    public async Task The_lock_lasts_5_minutes()
    {
        await using var app = await AppWithAliceAsync();
        for (var i = 0; i < 5; i++)
        {
            await SignInAsync(app, "alice@example.test", "wrong");
        }

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var until = await users.GetLockoutEndDateAsync((await users.FindByEmailAsync("alice@example.test"))!);

        Assert.InRange(until!.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(4.5), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task The_lock_is_a_setting_and_ends_by_itself()
    {
        await using var app = await AppWithAliceAsync(new() { ["Lockout:MaxFailedAttempts"] = "2", ["Lockout:Duration"] = "00:00:05" });
        await SignInAsync(app, "alice@example.test", "wrong");
        await SignInAsync(app, "alice@example.test", "wrong");
        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(app, "alice@example.test", TestApp.Password)).StatusCode);

        await Task.Delay(TimeSpan.FromSeconds(5.5), Cancel);

        Assert.Equal(HttpStatusCode.OK, (await SignInAsync(app, "alice@example.test", TestApp.Password)).StatusCode);
    }

    [Fact]
    public async Task Wrong_passwords_sent_at_the_same_moment_lock_sign_in_too()
    {
        await using var app = await AppWithAliceAsync();

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => SignInAsync(app, "alice@example.test", "wrong")));

        await AssertRefusedAsync(await SignInAsync(app, "alice@example.test", TestApp.Password));
    }

    [Fact]
    public async Task A_password_of_more_than_128_characters_is_not_accepted()
    {
        await using var app = await AppWithAliceAsync();
        var longPassword = "Aa1!" + new string('x', 125);
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
            var bob = new AppUser { Id = Guid.NewGuid(), UserName = "bob@example.test", Email = "bob@example.test", Name = "Bob Lind" };
            Assert.True((await users.CreateAsync(bob, longPassword)).Succeeded);
        }

        await AssertRefusedAsync(await SignInAsync(app, "bob@example.test", longPassword));
    }

    [Fact]
    public async Task Passwords_are_hashed_with_PBKDF2_SHA512_at_220000_iterations()
    {
        await using var app = new TestApp(postgres);
        var alice = await app.CreateUserAsync("alice@example.test", "Alice Berg");

        // Identity's version 3 format: marker, pseudo-random function (2 = HMAC-SHA512), iteration count.
        var hash = Convert.FromBase64String(alice.PasswordHash!);

        Assert.Equal(1, hash[0]);
        Assert.Equal(2u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(1)));
        Assert.Equal(220_000u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(5)));
    }
}
