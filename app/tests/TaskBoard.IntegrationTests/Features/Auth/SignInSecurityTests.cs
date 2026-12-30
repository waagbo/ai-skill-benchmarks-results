using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts.Auth;
using TaskBoard.IntegrationTests.Infrastructure;
using TaskBoard.Server.Features.Auth;

namespace TaskBoard.IntegrationTests.Features.Auth;

public class SignInSecurityTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static Task<HttpResponseMessage> PostSignIn(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/auth/sign-in", new SignInRequest(email, password), Cancel);

    private async Task CreateUserAsync(string email, string name)
    {
        using var scope = app.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        await users.CreateAsync(new AppUser { UserName = email, Email = email, Name = name }, TaskBoardApp.Password);
    }

    [Fact]
    public async Task The_sign_in_cookie_is_HttpOnly_same_site_and_usable_over_plain_http()
    {
        var client = app.CreateAnonymousClient();
        await client.UseFreshAntiforgeryTokenAsync();

        var response = await PostSignIn(client, TaskBoardApp.Alice, TaskBoardApp.Password);

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith(".AspNetCore.Identity.Application="));
        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.Contains("expires=", cookie);
        Assert.DoesNotContain("secure", cookie);
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_email_are_refused_alike()
    {
        // A User of its own: a failed attempt on a seeded one can make sign-ins running in parallel fail.
        const string email = "mistyped@example.test";
        await CreateUserAsync(email, "Mis Typed");
        var client = app.CreateAnonymousClient();
        await client.UseFreshAntiforgeryTokenAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, (await PostSignIn(client, email, "wrong")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await PostSignIn(client, "nobody@example.test", "wrong")).StatusCode);
    }

    [Fact]
    public async Task Repeated_failed_sign_ins_lock_the_User_out()
    {
        // A User of its own, so that locking it out disturbs no other test.
        const string email = "lockout@example.test";
        await CreateUserAsync(email, "Lock Out");

        var client = app.CreateAnonymousClient();
        await client.UseFreshAntiforgeryTokenAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await PostSignIn(client, email, "wrong");
        }

        var response = await PostSignIn(client, email, TaskBoardApp.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_state_changing_request_without_the_anti_forgery_token_is_rejected()
    {
        var anonymous = app.CreateAnonymousClient();
        Assert.Equal(HttpStatusCode.BadRequest, (await PostSignIn(anonymous, TaskBoardApp.Alice, TaskBoardApp.Password)).StatusCode);

        var signedIn = await app.SignInAsync(TaskBoardApp.Alice);
        signedIn.DefaultRequestHeaders.Clear();

        Assert.Equal(HttpStatusCode.BadRequest, (await signedIn.PostAsync("/api/auth/sign-out", null, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync("/api/auth/me", Cancel)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/auth/me")]
    [InlineData("POST", "/api/auth/sign-out")]
    [InlineData("GET", "/api/no-such-thing")]
    public async Task Anonymous_requests_are_refused(string method, string url)
    {
        var client = app.CreateAnonymousClient();
        await client.UseFreshAntiforgeryTokenAsync();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), url), Cancel);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_the_session()
    {
        var client = await app.SignInAsync(TaskBoardApp.Alice);

        var response = await client.PostAsync("/api/auth/sign-out", null, Cancel);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me", Cancel)).StatusCode);
    }

    [Fact]
    public async Task A_sign_in_cookie_is_still_valid_after_a_restart()
    {
        var cookies = new CookieContainerHandler();
        var before = app.CreateDefaultClient(cookies);
        await before.UseFreshAntiforgeryTokenAsync();
        (await PostSignIn(before, TaskBoardApp.Alice, TaskBoardApp.Password)).EnsureSuccessStatusCode();

        await using var restarted = app.Restart();
        var after = restarted.CreateDefaultClient(new CookieContainerHandler(cookies.Container));

        var user = await after.GetFromJsonAsync<CurrentUser>("/api/auth/me", Cancel);
        Assert.Equal(TaskBoardApp.Alice, user!.Email);
    }
}
