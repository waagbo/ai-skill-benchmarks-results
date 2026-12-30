using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using TaskBoard.Client.Services;

namespace TaskBoard.Client.Components;

/// <summary>
/// The base of a dialog. It closes when the session ends: what was asked belongs to the session, and must
/// not stay over the sign-in page.
/// </summary>
public abstract class SessionDialog : ComponentBase, IDisposable
{
    [Inject]
    private SessionState Session { get; set; } = default!;

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    [CascadingParameter]
    public IDialogInstance Dialog { get; set; } = default!;

    public void Dispose()
    {
        Session.Changed -= CloseWithSession;
        GC.SuppressFinalize(this);
    }

    protected override void OnInitialized() => Session.Changed += CloseWithSession;

    /// <summary>
    /// Back, forward or a link, for a NavigationLock of the dialog. The dialog belongs to the page that is left,
    /// so it closes with it. While it awaits an answer, the page stays instead.
    /// </summary>
    protected async Task LeaveWithPageAsync(LocationChangingContext leaving, bool awaiting)
    {
        if (awaiting)
        {
            leaving.PreventNavigation();
            return;
        }

        await Dialog.CancelAsync();
    }

    /// <summary>
    /// Blocks or frees Escape for the open dialog, by the library's own script, which it uses for
    /// DialogOptions.PreventDismissOnEscape. That option is read once, when the dialog opens.
    /// </summary>
    protected ValueTask SetEscapeBlockedAsync(bool blocked) => Js.InvokeVoidAsync(
        "Microsoft.FluentUI.Blazor.Components.Dialog.SetPreventEscapeClose", Dialog.Id, blocked);

    private void CloseWithSession()
    {
        if (Session.User is null)
        {
            InvokeAsync(Dialog.CancelAsync);
        }
    }
}
