using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class LabelPicker
{
    private bool _open;
    private Guid? _renaming;
    private string _newName = "";
    private string _name = "";
    private LabelColor _color = LabelColor.Purple;
    private string? _error;

    [Parameter, EditorRequired]
    public CardEdit Edit { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    private void StartRename(LabelDto label) => (_renaming, _newName, _error) = (label.Id, label.Name, null);

    // Creating and renaming change the board for everyone, so they are sent at once.
    private async Task RenameAsync(LabelDto label)
    {
        if (await ApplyAsync(Api.PutAsync($"api/labels/{label.Id}", new RenameLabelRequest(_newName))))
        {
            _renaming = null;
        }
    }

    private async Task CreateAsync()
    {
        if (await ApplyAsync(Api.PostAsync($"api/boards/{Board.Id}/labels", new CreateLabelRequest(_name, _color))))
        {
            _name = "";
        }
    }

    private async Task<bool> ApplyAsync(Task<ApiResult<Nothing>> change)
    {
        var result = await change;
        _error = result.Error;
        if (result.Ok)
        {
            await Actions.ReloadAsync();
        }

        return result.Ok;
    }

    private void OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            _open = false;
        }
    }
}
