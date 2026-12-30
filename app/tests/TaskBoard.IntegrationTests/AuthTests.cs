using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

[Collection(AppCollection.Name)]
public sealed class AuthTests(AppFixture app)
{
    [Theory]
    [InlineData("/api/auth/me")]
    [InlineData("/api/does-not-exist")]
    public async Task Data_endpoints_answer_401_without_a_session(string url)
    {
        var response = await app.CreateClient().GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_email_and_wrong_password_give_the_same_answer()
    {
        var client = app.CreateClient();

        var unknown = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nobody@example.test", AppFixture.Password));
        var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(AppFixture.Alice, "Wrong-1!"));

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(unknown.StatusCode, wrong.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await wrong.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Signing_in_starts_a_session_and_signing_out_ends_it()
    {
        var client = await app.SignInAsync(AppFixture.Alice);

        var me = await client.GetFromJsonAsync<UserDto>("/api/auth/me");
        Assert.Equal("Alice Berg", me!.Name);

        (await client.PostAsync("/api/auth/logout", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task The_session_cookie_is_http_only_and_same_site()
    {
        var response = await app.CreateClient().PostAsJsonAsync("/api/auth/login", new LoginRequest(AppFixture.Bob, AppFixture.Password));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task No_users_are_seeded_outside_Development()
    {
        using var production = app.WithEmptyDatabase("Production");

        using var scope = production.Services.CreateScope();

        Assert.Empty(scope.ServiceProvider.GetRequiredService<AppDbContext>().Users);
        await Task.CompletedTask;
    }
}
