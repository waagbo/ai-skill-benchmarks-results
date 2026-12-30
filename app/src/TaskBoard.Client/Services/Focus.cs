using Microsoft.JSInterop;

namespace TaskBoard.Client.Services;

public static class Focus
{
    /// <summary>
    /// For components that expose no element reference, such as FluentMenuButton.
    /// Does nothing when there is no element with that id.
    /// </summary>
    public static async Task FocusByIdAsync(this IJSRuntime js, string id)
    {
        // Null when the element is gone, for example because the card or list was removed.
        await using var element = await js.InvokeAsync<IJSObjectReference?>("document.getElementById", id);
        if (element is not null)
        {
            await element.InvokeVoidAsync("focus");
        }
    }
}
