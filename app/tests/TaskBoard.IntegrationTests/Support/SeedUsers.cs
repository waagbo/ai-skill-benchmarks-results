using System.Net;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.IntegrationTests.Support;

/// <summary>The seeded users, as listed in TASK.md.</summary>
public static class SeedUsers
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";
    public const string Password = "Passw0rd!";

    public static async Task<Browser> SignedInAsync(this AppFixture app, string email)
    {
        var browser = app.NewBrowser();
        using var response = await browser.PostAsync(ApiRoutes.SignIn, new SignInRequest(email, Password));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return browser;
    }
}
