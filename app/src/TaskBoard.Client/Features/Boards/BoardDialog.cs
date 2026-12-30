using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace TaskBoard.Client.Features.Boards;

/// <summary>A dialog over the open board. It closes itself when the user can no longer see that board.</summary>
public abstract class BoardDialog : ComponentBase, IDisposable
{
    [CascadingParameter] public IDialogInstance Dialog { get; set; } = default!;

    [Parameter, EditorRequired] public BoardState State { get; set; } = default!;

    protected override void OnInitialized() => State.Gone += Close;

    public void Dispose() => State.Gone -= Close;

    // The overview is taking the board's place.
    private void Close() => _ = Dialog.CancelAsync();
}
