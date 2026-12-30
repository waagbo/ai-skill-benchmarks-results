using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

/// <summary>A dialog about one board. It closes when the user leaves the page, for example with the back button.</summary>
public abstract class BoardDialog : ComponentBase, IDisposable
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [CascadingParameter]
    public IDialogInstance Dialog { get; set; } = default!;

    /// <summary>The board as it was when the dialog was opened.</summary>
    [Parameter, EditorRequired]
    public BoardDto Board { get; set; } = default!;

    /// <summary>Tells whoever opened the dialog that the board is different now.</summary>
    [Parameter]
    public EventCallback<BoardDto> BoardChanged { get; set; }

    /// <summary>The board as it is now, as far as the dialog knows.</summary>
    protected BoardDto Current { get; private set; } = default!;

    protected override void OnInitialized()
    {
        Current = Board;
        Navigation.LocationChanged += CloseOnLeaving;
    }

    protected Task UseAsync(BoardDto board)
    {
        Current = board;
        StateHasChanged();
        return BoardChanged.InvokeAsync(board);
    }

    public void Dispose()
    {
        Navigation.LocationChanged -= CloseOnLeaving;
        GC.SuppressFinalize(this);
    }

    private async void CloseOnLeaving(object? sender, LocationChangedEventArgs args) => await Dialog.CancelAsync();
}
