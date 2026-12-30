using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class AssigneePicker
{
    private bool _open;

    [Parameter, EditorRequired]
    public CardEdit Edit { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    private void OnKeyDown(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            _open = false;
        }
    }
}
