using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class SignInTests(PostgresServer postgres)
{
    [Fact]
    public async Task A_user_signs_in_with_email_and_password()
    {
        await using var app = new TestApp(postgres);
        await app.CreateUserAsync("alice@example.test", "Alice Berg");
        var browser = app.Browser();

        var login = await browser.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", TestApp.Password), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var me = await browser.GetFromJsonAsync<UserDto>("/api/auth/me", TestContext.Current.CancellationToken);
        Assert.Equal("Alice Berg", me!.Name);
    }

    [Fact]
    public async Task Without_a_sign_in_there_is_no_user()
    {
        await using var app = new TestApp(postgres);

        var me = await app.Browser().GetAsync("/api/auth/me", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }
}
