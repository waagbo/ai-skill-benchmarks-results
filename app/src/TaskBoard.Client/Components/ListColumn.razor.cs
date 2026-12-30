using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class ListColumn
{
    [Parameter, EditorRequired]
    public ListDto List { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter, EditorRequired]
    public CardFilter Filter { get; set; } = null!;

    [Parameter]
    public DragItem? Dragged { get; set; }

    [Parameter]
    public DragItem? Over { get; set; }

    [Parameter]
    public EventCallback<FluentDragEventArgs<DragItem>> OnDragOver { get; set; }

    [Parameter]
    public EventCallback<FluentDragEventArgs<DragItem>> OnDrop { get; set; }

    private bool _renaming;

    private Task<string?> RenameAsync(string name) =>
        Actions.RunAsync(Api.PutAsync($"api/lists/{List.Id}", new ListNameRequest(name)));

    private CardSummary? Moving => Board.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == Dragged?.CardId);

    /// <summary>
    /// The card being dragged marks its own place while it is over itself, and steps out of the way
    /// once a placeholder shows somewhere else. It must stay in the page or the browser ends the drag.
    /// </summary>
    private string? SourceClass(Guid cardId)
    {
        if (Dragged?.CardId != cardId || Over is null)
        {
            return null;
        }

        var stays = Over.CardId == cardId
            || (Over.CardId is null && Over.ListId == Dragged.ListId
                && Board.Lists.Single(l => l.Id == Dragged.ListId).Cards[^1].Id == cardId);
        return stays ? "drop-placeholder" : "moved-away";
    }

    [Parameter]
    public EventCallback<Guid> OnOpenCard { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    private Task<string?> AddCardAsync(string title) =>
        Actions.RunAsync(Api.PostAsync($"api/lists/{List.Id}/cards", new AddCardRequest(title)));
}
