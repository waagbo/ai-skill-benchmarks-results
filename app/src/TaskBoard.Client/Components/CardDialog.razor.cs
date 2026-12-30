using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public sealed partial class CardDialog : IDisposable
{
    private const string Archived = "This card has been archived.";

    private FluentDialog? _dialog;
    private CardDetail? _card;
    private CardEdit? _edit;
    private string? _error;
    private bool _conflict;
    private bool _busy;
    private bool _shown;
    private string? _gone; // why there is no card to show any more
    private TypedText[] _unsent = []; // typed here and no longer possible to send
    private string? _unsentWhy;
    private readonly Drafts _drafts = new();
    private IDisposable? _following;

    [Parameter, EditorRequired]
    public Guid CardId { get; set; }

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    /// <summary>Why the board can no longer be reached, once that is so.</summary>
    [Parameter]
    public string? Lost { get; set; }

    [Parameter]
    public EventCallback OnClosed { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    [CascadingParameter]
    public Followers Followers { get; set; } = null!;

    /// <summary>Whether something has been typed or chosen here and not sent.</summary>
    private bool Unsaved => Board.CanEdit() && (_edit is { HasChanges: true } || _drafts.Read().Length > 0);

    /// <summary>The card is fetched when the dialog opens, so it shows the latest version.</summary>
    protected override async Task OnInitializedAsync()
    {
        _following = Followers.Follow(RefreshAsync);
        var result = await Api.GetAsync<CardDetail>($"api/cards/{CardId}");
        if (result.Value is { } card)
        {
            Show(card);
        }
        else
        {
            await LeaveAsync(result.Error);
        }
    }

    public void Dispose() => _following?.Dispose();

    /// <summary>
    /// The page has a newer board. The forms are still here while this runs, so their text can be taken
    /// before a change of role or lost access removes them.
    /// </summary>
    protected override void OnParametersSet()
    {
        if (Lost is not null)
        {
            Close(Lost);
        }
        else if (!Board.CanEdit() && _edit is not null && _gone is null && Typed() is { Length: > 0 } typed)
        {
            (_unsent, _unsentWhy) = ([.. _unsent, .. typed], Stranding.ViewOnly);
            _edit = new CardEdit(_card!); // the text is kept above; the form starts over if it comes back
            (_error, _conflict) = (null, false);
        }
    }

    private TypedText[] Typed() => [.. _edit?.Typed() ?? [], .. _drafts.Read()];

    /// <summary>There is no card to work on any more. What was typed stays until the dialog is closed.</summary>
    private void Close(string why)
    {
        if (_gone is null)
        {
            _unsent = [.. _unsent, .. Typed()];
        }

        _gone = why;
    }

    private void DismissUnsent() => _unsent = [];

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_shown && _edit is not null)
        {
            _shown = true;
            await _dialog!.ShowAsync();
        }
    }

    private void Show(CardDetail card)
    {
        (_card, _error, _conflict) = (card, null, false);
        _edit = _edit is null ? new CardEdit(card) : CardEdit.Following(_edit, card);
    }

    /// <summary>The board has changed: someone else may have changed this card.</summary>
    private async Task<bool> RefreshAsync()
    {
        if (_gone is not null)
        {
            return true;
        }

        if (_edit is null || _busy)
        {
            return false; // not looked at yet: ask again, also if our own save comes to nothing
        }

        var result = await Api.CheckAsync<CardDetail>($"api/cards/{CardId}", ApiClient.FetchPatience);
        if (_busy)
        {
            return false; // our own save or removal is underway
        }

        if (result.Status == HttpStatusCode.NotFound)
        {
            Close(Archived);
        }
        else if (result.Value is { } card)
        {
            // Decided now, not when the request was made: the user may have typed meanwhile.
            switch (CardChanges.Read(_edit.Version, card.Version, Unsaved))
            {
                case CardNews.Show:
                    Show(card);
                    break;
                case CardNews.Warn:
                    (_error, _conflict) = (CardChanges.ByOthers, true);
                    break;
            }
        }
        else
        {
            return false;
        }

        StateHasChanged();
        return true;
    }

    /// <summary>Loads the newer version over the unsaved card edits. A comment being written stays.</summary>
    private async Task ReloadAsync()
    {
        await Actions.ReloadAsync();
        var result = await Api.GetAsync<CardDetail>($"api/cards/{CardId}");
        if (result.Value is { } card)
        {
            Show(card);
        }
        else if (result.Status == HttpStatusCode.NotFound)
        {
            Close(Archived);
        }
        else
        {
            _error = result.Error;
        }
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
        if (result.Ok || (result.Status == HttpStatusCode.NotFound && Typed().Length == 0))
        {
            await LeaveAsync(result.Error); // still busy: the new version is our own doing
            return;
        }

        _busy = false;
        if (result.Status == HttpStatusCode.NotFound)
        {
            Close(result.Error!); // closing the dialog would take the typed text with it
            await Actions.ReloadAsync();
            return;
        }
        // The edits stay on screen; after a conflict until the user chooses to reload.
        (_error, _conflict) = (result.Error, result.Status == HttpStatusCode.Conflict);
        if (!_conflict)
        {
            await Actions.ReloadAsync(); // the choices may have changed, such as a list having gone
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
