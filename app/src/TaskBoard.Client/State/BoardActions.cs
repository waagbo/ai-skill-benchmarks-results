using System.Net;
using TaskBoard.Client.Services;

namespace TaskBoard.Client.State;

/// <summary>What the parts of the board page do after asking the server for a change.</summary>
public sealed class BoardActions(Func<string?, Task> reload, Action<string> offerReload)
{
    /// <summary>Fetches the board again, showing <paramref name="notice"/> if there is one.</summary>
    public Task ReloadAsync(string? notice = null) => reload(notice);

    /// <summary>
    /// Reloads after a change. If the board is no longer as the user saw it, reloads and says why.
    /// Returns a message for any other failure, for the form to show.
    /// </summary>
    public async Task<string?> RunAsync<T>(Task<ApiResult<T>> change)
    {
        var result = await change;
        if (result.Ok || result.Status is HttpStatusCode.NotFound or HttpStatusCode.Conflict or HttpStatusCode.Forbidden)
        {
            await ReloadAsync(result.Error);
            return null;
        }

        return result.Error;
    }

    /// <summary>
    /// A change to a card the user has seen. If the card has changed since, nothing was written: say so
    /// and offer a reload rather than changing the screen under the user.
    /// </summary>
    public async Task RunCardChangeAsync<T>(Task<ApiResult<T>> change)
    {
        var result = await change;
        if (result.Status == HttpStatusCode.Conflict)
        {
            offerReload(result.Error!);
        }
        else
        {
            await ReloadAsync(result.Error);
        }
    }
}
