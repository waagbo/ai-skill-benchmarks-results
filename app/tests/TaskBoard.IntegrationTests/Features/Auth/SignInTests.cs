using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;
using TaskBoard.IntegrationTests.Infrastructure;

namespace TaskBoard.IntegrationTests.Features.Auth;

public class SignInTests(TaskBoardApp app)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(TaskBoardApp.Alice, "Alice Berg")]
    [InlineData(TaskBoardApp.Bob, "Bob Lind")]
    [InlineData(TaskBoardApp.Carol, "Carol Dahl")]
    public async Task A_seeded_user_can_sign_in(string email, string name)
    {
        var client = await app.SignInAsync(email);

        var user = await client.GetFromJsonAsync<CurrentUser>("/api/auth/me", Cancel);

        Assert.Equal(email, user!.Email);
        Assert.Equal(name, user.Name);
    }
}
