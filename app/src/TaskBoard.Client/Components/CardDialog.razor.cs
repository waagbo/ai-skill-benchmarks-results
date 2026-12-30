using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class CardDialog
{
    private FluentDialog? _dialog;
    private CardEdit? _edit;
    private string? _error;
    private bool _conflict;
    private bool _busy;
    private bool _shown;

    [Parameter, EditorRequired]
    public Guid CardId { get; set; }

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter]
    public EventCallback OnClosed { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    /// <summary>The card is fetched when the dialog opens, so it shows the latest version.</summary>
    protected override Task OnInitializedAsync() => LoadAsync();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_shown && _edit is not null)
        {
            _shown = true;
            await _dialog!.ShowAsync();
        }
    }

    private async Task LoadAsync()
    {
        var result = await Api.GetAsync<CardDetail>($"api/cards/{CardId}");
        if (result.Value is { } card)
        {
            (_edit, _error, _conflict) = (new CardEdit(card), null, false);
        }
        else
        {
            await LeaveAsync(result.Error);
        }
    }

    private async Task ReloadAsync()
    {
        _edit = null;
        _shown = false;
        await Actions.ReloadAsync();
        await LoadAsync();
    }

    private Task SaveAsync() =>
        SendAsync(edit => Api.PutAsync($"api/cards/{CardId}", edit.ToRequest()));

    /// <summary>Archives the card at once; edits that were not saved are dropped.</summary>
    private Task RemoveAsync() =>
        SendAsync(edit => Api.PostAsync($"api/cards/{CardId}/archive", new CardVersionRequest(edit.Version)));

    private async Task SendAsync(Func<CardEdit, Task<ApiResult<Nothing>>> send)
    {
        if (_busy || _edit is null)
        {
            return;
        }

        _busy = true;
        var result = await send(_edit);
        _busy = false;

        if (result.Ok || result.Status == HttpStatusCode.NotFound)
        {
            await LeaveAsync(result.Error);
        }
        else
        {
            // The edits stay on screen; after a conflict until the user chooses to reload.
            (_error, _conflict) = (result.Error, result.Status == HttpStatusCode.Conflict);
            if (!_conflict)
            {
                await Actions.ReloadAsync(); // the choices may have changed, such as a list having gone
            }
        }
    }

    /// <summary>Closes and brings the board up to date.</summary>
    private async Task LeaveAsync(string? notice)
    {
        await CloseAsync();
        await Actions.ReloadAsync(notice);
    }

    private async Task CloseAsync()
    {
        if (_dialog is not null && _shown)
        {
            await _dialog.HideAsync();
        }

        await OnClosed.InvokeAsync();
    }

    private async Task OnStateChangeAsync(DialogEventArgs e)
    {
        // Escape closes the window by itself: tell the page, so that it drops the edits.
        if (e.State == DialogState.Closed)
        {
            await OnClosed.InvokeAsync();
        }
    }
}
