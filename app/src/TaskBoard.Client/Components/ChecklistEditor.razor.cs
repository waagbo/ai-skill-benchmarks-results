using Microsoft.AspNetCore.Components;
using TaskBoard.Client.State;

namespace TaskBoard.Client.Components;

public partial class ChecklistEditor
{
    [Parameter, EditorRequired]
    public CardEdit Edit { get; set; } = null!;

    private void Remove(ChecklistEdit item) => Edit.Checklist.Remove(item);

    private Task<string?> AddAsync(string text)
    {
        Edit.AddItem(text);
        StateHasChanged();
        return Task.FromResult<string?>(null);
    }
}
