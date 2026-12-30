namespace TaskBoard.Client.Services;

/// <summary>
/// Drops a submit that arrives while the one before it is still on its way, so a double press
/// adds one thing. Each form has its own.
/// </summary>
public sealed class SubmitOnce
{
    private bool busy;

    public async Task RunAsync(Func<Task> submit)
    {
        if (busy)
        {
            return;
        }

        busy = true;
        try
        {
            await submit();
        }
        finally
        {
            busy = false;
        }
    }
}
