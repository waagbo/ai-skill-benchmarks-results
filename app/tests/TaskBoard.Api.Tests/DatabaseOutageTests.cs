using System.Diagnostics;
using System.Net;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

/// <summary>The database stops, or stops answering, under a running server.</summary>
public class DatabaseOutageTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("stop", "start")] // Down: connections are refused.
    [InlineData("pause", "unpause")] // Does not answer: connections hang.
    public async Task The_api_answers_with_an_error_and_recovers(string fail, string recover)
    {
        var container = await DatabaseContainerAsync();
        using var signedIn = app.NewBrowser();
        await signedIn.SignInAsync("alice@example.test");
        var signOutToken = await signedIn.TokenAsync();
        using var visitor = app.NewBrowser();
        var signInToken = await visitor.TokenAsync();

        await DockerAsync(fail, container);
        try
        {
            var read = await signedIn.GetAsync(ApiRoutes.Boards);
            var signIn = await visitor.SendAsync(
                HttpMethod.Post, ApiRoutes.SignIn,
                new SignInRequest("alice@example.test", Browser.SeedPassword), signInToken);
            var signOut = await signedIn.SendAsync(HttpMethod.Post, ApiRoutes.SignOut, token: signOutToken);

            foreach (var answer in new[] { read, signIn, signOut })
            {
                // Not "wrong password", and not "signed out".
                Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
                HeaderTests.AssertProtected(answer);
                await HeaderTests.AssertNoInternalsAsync(answer);
            }

            // The client itself still loads, to show that something failed.
            Assert.Equal(HttpStatusCode.OK, (await signedIn.GetAsync("/")).StatusCode);
        }
        finally
        {
            await DockerAsync(recover, container);
        }

        await EventuallyOkAsync(signedIn, ApiRoutes.Boards); // The failed sign-out changed nothing.
        await visitor.SignInAsync("alice@example.test");
    }

    private async Task<string> DatabaseContainerAsync()
    {
        var found = await app.App.ResourceNotifications.WaitForResourceAsync(
            "postgres",
            e => e.Snapshot.Properties.Any(p => p.Name == "container.id" && p.Value is string),
            Browser.Cancel);
        return (string)found.Snapshot.Properties.Single(p => p.Name == "container.id").Value!;
    }

    private static async Task DockerAsync(string command, string container)
    {
        using var docker = Process.Start(new ProcessStartInfo("docker", [command, container])
        {
            RedirectStandardOutput = true,
        })!;
        await docker.WaitForExitAsync(CancellationToken.None);
        Assert.Equal(0, docker.ExitCode);
    }

    private static async Task EventuallyOkAsync(Browser browser, string route)
    {
        var limit = Stopwatch.StartNew();
        while (true)
        {
            var answer = await browser.GetAsync(route);
            if (answer.IsSuccessStatusCode || limit.Elapsed > TimeSpan.FromSeconds(30))
            {
                Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), Browser.Cancel);
        }
    }
}
