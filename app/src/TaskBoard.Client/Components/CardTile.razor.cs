using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class CardTile
{
    [Parameter, EditorRequired]
    public CardSummary Card { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    /// <summary>An unseen copy that gives the drop placeholder the size of the dragged card.</summary>
    [Parameter]
    public bool Ghost { get; set; }

    [Parameter]
    public EventCallback<Guid> OnOpen { get; set; }

    private Task OpenAsync() => OnOpen.InvokeAsync(Card.Id);

    private Task KeyDownAsync(KeyboardEventArgs e) => e.Key is "Enter" or " " ? OpenAsync() : Task.CompletedTask;
}
