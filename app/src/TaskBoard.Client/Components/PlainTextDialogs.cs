using System.Net;
using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Components;

/// <summary>
/// The library renders a message box's message as HTML. These encode it, so that it may hold what a User typed.
/// Calling the library's methods directly stops the build (<c>BannedSymbols.txt</c>).
/// </summary>
public static class PlainTextDialogs
{
    /// <summary>The title and the button texts are passed on as they are: use the app's own words.</summary>
    public static Task<DialogResult> ConfirmTextAsync(
        this IDialogService dialogs, string message, string title, string confirm, string cancel)
    {
#pragma warning disable RS0030 // The one place that may call it, since the message is encoded here.
        return dialogs.ShowConfirmationAsync(WebUtility.HtmlEncode(message), title, confirm, cancel);
#pragma warning restore RS0030
    }
}
