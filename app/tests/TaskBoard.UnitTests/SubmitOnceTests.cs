using TaskBoard.Client.Services;

namespace TaskBoard.UnitTests;

public class SubmitOnceTests
{
    [Fact]
    public async Task A_second_press_is_dropped_until_the_first_has_finished()
    {
        var form = new SubmitOnce();
        var server = new TaskCompletionSource();
        var sent = 0;

        var first = form.RunAsync(() => { sent++; return server.Task; });
        await form.RunAsync(() => { sent++; return Task.CompletedTask; });
        Assert.Equal(1, sent);

        server.SetResult();
        await first;
        await form.RunAsync(() => { sent++; return Task.CompletedTask; });
        Assert.Equal(2, sent);
    }

    [Fact]
    public async Task A_failed_submit_can_be_tried_again()
    {
        var form = new SubmitOnce();
        var sent = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => form.RunAsync(() => throw new InvalidOperationException()));
        await form.RunAsync(() => { sent++; return Task.CompletedTask; });

        Assert.Equal(1, sent);
    }
}
