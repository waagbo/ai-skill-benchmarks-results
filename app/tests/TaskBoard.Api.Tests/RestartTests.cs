using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class RestartTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_restart_neither_repeats_nor_resets_the_data()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");
        var before = await browser.ReadAsync<BoardSummary[]>(ApiRoutes.Boards);

        var restarted = DateTime.UtcNow;
        var command = await app.App.ResourceCommands.ExecuteCommandAsync(
            TaskBoardApp.Web, KnownResourceCommands.RestartCommand, Browser.Cancel);
        Assert.True(command.Success, command.Message);
        await app.App.ResourceNotifications.WaitForResourceAsync(
            TaskBoardApp.Web,
            e => e.Snapshot.State?.Text == KnownResourceStates.Running && e.Snapshot.StartTimeStamp?.ToUniversalTime() >= restarted,
            Browser.Cancel);
        await app.WaitUntilListeningAsync(TaskBoardApp.Web, Browser.Cancel);

        // The same session and the same board: a new seed would have made new ones.
        Assert.Equal(before, await browser.ReadAsync<BoardSummary[]>(ApiRoutes.Boards));
    }
}
