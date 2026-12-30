using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Rules;

namespace TaskBoard.Client.Shared;

/// <summary>
/// What the small forms that ask for a name share. The field holds <see cref="Name"/> and has the focus at first,
/// an empty name is not sent, one submit goes at a time, and Escape cancels.
/// </summary>
public abstract class NameFormBase : ComponentBase
{
    private bool _busy;

    /// <summary>What the name field holds at first.</summary>
    [Parameter] public string Name { get; set; } = "";

    [Parameter] public EventCallback OnCancel { get; set; }

    /// <summary>The name field, which the markup sets.</summary>
    protected FluentTextInput? Input { get; set; }

    protected string EnteredName { get; set; } = "";

    /// <summary>True after a submit without a name.</summary>
    protected bool Missing { get; private set; }

    protected override void OnInitialized() => EnteredName = Name;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await Input!.FocusAsync();
        }
    }

    /// <summary>Gives the name, without surrounding space, to <paramref name="submit"/> if there is one.</summary>
    protected async Task SubmitNameAsync(Func<string, Task> submit)
    {
        Missing = !NameRules.IsValid(EnteredName);
        if (Missing || _busy)
        {
            return;
        }

        _busy = true;
        await submit(EnteredName.Trim());
        _busy = false;
    }

    protected Task CancelOnEscapeAsync(KeyboardEventArgs key) =>
        key.Key == "Escape" ? OnCancel.InvokeAsync() : Task.CompletedTask;
}
