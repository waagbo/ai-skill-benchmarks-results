using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class SignInTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly TestApp _app = new(postgres);

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _app.DisposeAsync();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(TestApp.Alice, "Alice Berg")]
    [InlineData(TestApp.Bob, "Bob Lind")]
    [InlineData(TestApp.Carol, "Carol Dahl")]
    public async Task Seeded_users_can_sign_in(string email, string name)
    {
        var client = await _app.SignInAsync(email);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me", Ct);

        Assert.Equal(name, me!.Name);
        Assert.Equal(email, me.Email);
    }

    [Fact]
    public async Task The_cookie_is_http_only_and_same_site_strict()
    {
        var response = await _app.CreateClient().PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(TestApp.Alice, TestApp.Password), Ct);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie")).ToLowerInvariant();
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
    }

    [Fact]
    public async Task Wrong_email_and_wrong_password_give_the_same_answer()
    {
        var client = _app.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(TestApp.Alice, "nope"), Ct);
        var wrongEmail = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("x@example.test", "nope"), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrongEmail.StatusCode);
        // The bodies also carry a trace id, which differs for every request.
        var first = await wrongPassword.Content.ReadFromJsonAsync<Problem>(Ct);
        Assert.Equal(first, await wrongEmail.Content.ReadFromJsonAsync<Problem>(Ct));
        Assert.StartsWith("Sign-in failed.", first!.Detail);
    }

    private sealed record Problem(string Title, string Detail);

    [Fact]
    public async Task Repeated_failures_lock_the_account()
    {
        var client = _app.CreateClient();
        for (var attempt = 0; attempt < 5; attempt++)
            await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(TestApp.Bob, "nope"), Ct);

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(TestApp.Bob, TestApp.Password), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Calls_without_a_cookie_are_rejected()
    {
        var response = await _app.CreateClient().GetAsync("/api/auth/me", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var client = await _app.SignInAsync(TestApp.Alice);

        (await client.PostAsync("/api/auth/logout", null, Ct)).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Ct)).StatusCode);
    }
}
