using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.State;

namespace TaskBoard.Client.Components;

/// <summary>
/// A one-field form behind a button: used to add boards, lists, cards and checklist items. With
/// <see cref="StartOpen"/> there is no button: the form shows at once and closing it is up to the parent.
/// </summary>
public sealed partial class InlineAdd : IDisposable
{
    private FluentTextInput? _input;
    private bool _open;
    private bool _focus;
    private bool _busy;
    private int _round;
    private string _value = "";
    private string? _error;
    private IDisposable? _draft;

    [CascadingParameter]
    public Drafts? Drafts { get; set; }

    /// <summary>What unsent text is called where it is shown, if not by the input's label.</summary>
    [Parameter]
    public string? DraftLabel { get; set; }

    /// <summary>The list this form belongs to, if any.</summary>
    [Parameter]
    public Guid? ListId { get; set; }

    [Parameter]
    public bool StartOpen { get; set; }

    /// <summary>Stay open and empty after adding, ready for the next one.</summary>
    [Parameter]
    public bool KeepOpen { get; set; }

    [Parameter]
    public string InitialValue { get; set; } = "";

    [Parameter]
    public EventCallback OnClose { get; set; }

    [Parameter]
    public string OpenText { get; set; } = "";

    [Parameter, EditorRequired]
    public string InputLabel { get; set; } = "";

    [Parameter]
    public string SubmitText { get; set; } = "Add";

    [Parameter]
    public int MaxLength { get; set; }

    [Parameter]
    public string? OpenTestId { get; set; }

    [Parameter]
    public string? InputTestId { get; set; }

    [Parameter]
    public string? SubmitTestId { get; set; }

    /// <summary>Saves the text. Returns a message if that failed, else null.</summary>
    [Parameter, EditorRequired]
    public Func<string, Task<string?>> OnAdd { get; set; } = null!;

    private void Open() => (_open, _focus, _value, _error) = (true, true, "", null);

    protected override void OnInitialized()
    {
        if (StartOpen)
        {
            (_focus, _value) = (true, InitialValue);
        }

        _draft = Drafts?.Add(DraftLabel ?? InputLabel,
            () => (_open || StartOpen) && _value != InitialValue ? _value : "", ListId);
    }

    public void Dispose() => _draft?.Dispose();

    private Task Close()
    {
        _open = false;
        return OnClose.InvokeAsync();
    }

    private Task OnKeyDown(KeyboardEventArgs e) => e.Key == "Escape" ? Close() : Task.CompletedTask;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focus && _input is not null)
        {
            _focus = false;
            await _input.Element.FocusAsync();
        }
    }

    private async Task SubmitAsync()
    {
        if (_busy || string.IsNullOrWhiteSpace(_value))
        {
            return;
        }

        _busy = true;
        _error = await OnAdd(_value.Trim());
        _busy = false;
        if (_error is not null)
        {
            return;
        }

        if (KeepOpen)
        {
            // A new input element: a focused one keeps showing its old text when the value changes.
            (_value, _focus) = ("", true);
            _round++;
        }
        else
        {
            await Close();
        }
    }
}
