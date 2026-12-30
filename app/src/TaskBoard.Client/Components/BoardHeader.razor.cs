using Microsoft.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class BoardHeader
{
    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter]
    public EventCallback OnShowMembers { get; set; }

    [Parameter]
    public EventCallback OnShowArchived { get; set; }

    [Parameter, EditorRequired]
    public CardFilter Filter { get; set; } = null!;

    [Parameter]
    public EventCallback OnFilterChanged { get; set; }

    private Task ToggleAsync(Guid label)
    {
        Filter.Toggle(label);
        return OnFilterChanged.InvokeAsync();
    }

    private Task SetTextAsync(string? text)
    {
        Filter.Text = text ?? "";
        return OnFilterChanged.InvokeAsync();
    }
}
