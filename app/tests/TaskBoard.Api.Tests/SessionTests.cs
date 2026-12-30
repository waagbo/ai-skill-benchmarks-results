using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared.Auth;

namespace TaskBoard.Api.Tests;

public class SessionTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static readonly SignInRequest Alice = new(TaskBoardApp.Alice, TaskBoardApp.Password);

    private static async Task<string> SessionCookie(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/auth/sign-in", Alice);
        response.EnsureSuccessStatusCode();
        return Assert.Single(response.Headers.GetValues("Set-Cookie"));
    }

    [Fact]
    public async Task The_session_cookie_is_HttpOnly_and_SameSite_Strict()
    {
        var cookie = (await SessionCookie(app.CreateApiClient())).ToLowerInvariant();

        Assert.Contains("httponly", cookie);
        Assert.Contains("samesite=strict", cookie);
        Assert.DoesNotContain("secure", cookie);
    }

    [Fact]
    public async Task The_session_cookie_is_Secure_over_HTTPS()
    {
        var client = app.CreateApiClient();
        client.BaseAddress = new Uri("https://localhost");

        var cookie = (await SessionCookie(client)).ToLowerInvariant();

        Assert.Contains("; secure", cookie);
    }

    [Fact]
    public async Task A_change_without_the_anti_forgery_header_is_refused()
    {
        var client = app.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/sign-in", Alice);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task A_session_is_still_valid_after_a_restart()
    {
        var cookie = (await SessionCookie(app.CreateApiClient())).Split(';')[0];
        await using var restarted = app.Restart();
        var client = restarted.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add("Cookie", cookie);

        var me = await client.GetFromJsonAsync<UserInfo>("/api/auth/me");

        Assert.Equal(TaskBoardApp.Alice, me!.Email);
    }
}
