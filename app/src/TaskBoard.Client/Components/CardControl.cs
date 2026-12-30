using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace TaskBoard.Client.Components;

/// <summary>A component inside the card dialog: it disables its controls with the form and moves the focus.</summary>
public abstract class CardControl : ComponentBase
{
    /// <summary>The name of the cascading value behind <see cref="Off"/>.</summary>
    public const string InputsOff = nameof(InputsOff);

    private string[]? _focus;

    [Inject]
    private IJSRuntime Js { get; set; } = default!;

    /// <summary>The form is locked or a question is open: disable every control with it.</summary>
    [CascadingParameter(Name = InputsOff)]
    protected bool Off { get; set; }

    /// <summary>
    /// Once the component is drawn again, puts the focus on the first of these elements that is there. Call it
    /// before the edit that leads to the drawing.
    /// </summary>
    protected void FocusNext(params string[] ids) => _focus = ids;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus is { } ids && !Off)
        {
            _focus = null;
            await Js.InvokeVoidAsync("cardDialog.focusFirst", ids);
        }
    }
}
