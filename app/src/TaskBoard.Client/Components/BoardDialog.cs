using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>What the dialogs on a board share.</summary>
public abstract class BoardDialog : ComponentBase, IDisposable
{
    protected string? Error;
    protected bool Busy;

    [CascadingParameter]
    public IDialogInstance Dialog { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardStore Store { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    protected BoardDto Board => Store.Board!;

    protected override void OnInitialized() => Navigation.LocationChanged += OnLocationChanged;

    public void Dispose()
    {
        Navigation.LocationChanged -= OnLocationChanged;
        GC.SuppressFinalize(this);
    }

    /// <summary>Makes one change at a time and shows why if it fails.</summary>
    protected async Task<bool> TryAsync(Func<Task> change)
    {
        if (Busy)
        {
            return false;
        }

        Busy = true;
        Error = null;
        try
        {
            await change();
            return true;
        }
        catch (ApiException e)
        {
            Error = e.Message;
            return false;
        }
        finally
        {
            Busy = false;
        }
    }

    // A dialog belongs to its board. It must not stay open over another page, for instance after
    // the browser's Back button or when the session has ended.
    private void OnLocationChanged(object? sender, LocationChangedEventArgs e) => InvokeAsync(Dialog.CancelAsync);
}
