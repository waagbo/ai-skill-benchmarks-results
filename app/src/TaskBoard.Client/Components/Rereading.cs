namespace TaskBoard.Client.Components;

/// <summary>Reading again because something has changed, rather than because the User asked for it.</summary>
public static class Unprompted
{
    /// <summary>
    /// Runs a read that no handler of a component waits for. With the server away it fails without a word: all is
    /// read again once the connection is back. Any other failure goes to <paramref name="fail"/>, which is the
    /// component's <c>DispatchExceptionAsync</c>.
    /// </summary>
    public static async Task ReadAsync(Func<Task> read, Func<Exception, Task> fail)
    {
        try
        {
            await read();
        }
        catch (HttpRequestException)
        {
        }
        catch (Exception exception)
        {
            await fail(exception);
        }
    }
}

/// <summary>
/// For a read that may be asked for again before it is answered. Only what the latest one brings is taken: an earlier
/// one may be answered after it.
/// </summary>
public sealed class LatestRead
{
    private int reads;

    public async Task TakeAsync<T>(Func<Task<T>> read, Action<T> take)
    {
        var number = ++reads;
        var brought = await read();
        if (number == reads)
            take(brought);
    }
}
