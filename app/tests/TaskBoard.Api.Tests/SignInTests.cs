using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Auth;

namespace TaskBoard.Api.Tests;

public class SignInTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    [Theory]
    [InlineData(TaskBoardApp.Alice, "Alice Berg")]
    [InlineData(TaskBoardApp.Bob, "Bob Lind")]
    [InlineData(TaskBoardApp.Carol, "Carol Dahl")]
    public async Task A_seeded_User_signs_in_and_is_known_afterwards(string email, string name)
    {
        var client = await app.SignInAsync(email);

        var me = await client.GetFromJsonAsync<UserInfo>("/api/auth/me");

        Assert.Equal((email, name), (me!.Email, me.Name));
    }
}

public class SignOutTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    [Fact]
    public async Task After_signing_out_the_User_is_no_longer_known()
    {
        var client = await app.SignInAsync();

        var signOut = await client.PostAsync("/api/auth/sign-out", null);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
    }
}

public class FailedSignInTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private async Task<(HttpStatusCode Status, string Body)> Attempt(string email, string password)
    {
        var response = await app.CreateApiClient().PostAsJsonAsync("/api/auth/sign-in", new SignInRequest(email, password));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_unknown_email_and_a_wrong_password_get_the_same_answer()
    {
        var unknown = await Attempt("nobody@example.test", TaskBoardApp.Password);
        var wrong = await Attempt(TaskBoardApp.Alice, "not-the-password");

        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Status);
        Assert.Equal(unknown, wrong);
    }

    [Fact]
    public async Task Repeated_failures_lock_the_User_out_without_saying_so()
    {
        var first = await Attempt(TaskBoardApp.Bob, "wrong-1");
        for (var i = 2; i <= 5; i++)
            await Attempt(TaskBoardApp.Bob, $"wrong-{i}");

        var withTheRightPassword = await Attempt(TaskBoardApp.Bob, TaskBoardApp.Password);

        Assert.Equal(first, withTheRightPassword);
    }
}
