using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;

namespace TaskBoard.Client.Components;

/// <summary>
/// A dialog belongs to the page that opened it. The dialog host lives outside the router, so without
/// this a dialog would stay open after Back, or after an ended session has led to the sign-in page.
/// </summary>
public abstract class DialogBase : ComponentBase, IDisposable
{
    [Inject] private NavigationManager Navigation { get; set; } = null!;
    [Inject] private IJSRuntime Js { get; set; } = null!;

    [CascadingParameter] public IDialogInstance Dialog { get; set; } = null!;

    /// <summary>The accessible name of the dialog.</summary>
    protected abstract string Name { get; }

    /// <summary>The outermost element of the dialog's content.</summary>
    protected ElementReference Content { get; set; }

    protected override void OnInitialized() => Navigation.LocationChanged += CloseOnNavigation;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Js.InvokeVoidAsync("taskBoard.nameDialog", Content, Name);
        }
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= CloseOnNavigation;
        GC.SuppressFinalize(this);
    }

    private void CloseOnNavigation(object? sender, LocationChangedEventArgs args) => _ = InvokeAsync(Dialog.CancelAsync);
}
