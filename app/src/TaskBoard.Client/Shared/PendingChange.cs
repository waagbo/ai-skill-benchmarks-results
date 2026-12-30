using TaskBoard.Client.Api;

namespace TaskBoard.Client.Shared;

/// <summary>
/// The changes a component makes at the press of a button: whether one is under way, and the refusal to show.
/// What is on screen is reloaded after each, refused or not, as a refusal may mean that it is out of date.
/// </summary>
public sealed class PendingChange
{
    public bool Busy { get; private set; }

    /// <summary>The message of the latest refusal. A component may put a failed load here too.</summary>
    public string? Error { get; set; }

    public async Task RunAsync(Func<Task> change, Func<Task> reload)
    {
        Busy = true;
        Error = null;
        try
        {
            await change();
        }
        catch (ApiException e)
        {
            Error = e.Message;
        }

        await reload();
        Busy = false;
    }
}
