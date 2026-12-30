using System.Net;
using TaskBoard.Contracts.Auth;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Auth;

// Apart from SignInTests, which locks some of the seeded users.
public class SessionTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task Signing_in_over_a_live_session_starts_a_new_one_and_ends_the_old_one()
    {
        using var browser = await app.SignedInAsync(SeedUsers.Alice);
        using var copyOfAlices = browser.Copy();

        using var response = await browser.PostAsync(ApiRoutes.SignIn, new SignInRequest(SeedUsers.Bob, SeedUsers.Password));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(SeedUsers.Bob, (await browser.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Email);
        using var copied = await copyOfAlices.GetAsync(ApiRoutes.CurrentUser);
        Assert.Equal(HttpStatusCode.Unauthorized, copied.StatusCode);
    }

    [Fact]
    public async Task A_failed_sign_in_leaves_the_live_session_as_it_was()
    {
        using var browser = await app.SignedInAsync(SeedUsers.Alice);

        using var response = await browser.PostAsync(ApiRoutes.SignIn, new SignInRequest(SeedUsers.Bob, "wrong-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(SeedUsers.Alice, (await browser.GetJsonAsync<CurrentUser>(ApiRoutes.CurrentUser))!.Email);
    }
}
