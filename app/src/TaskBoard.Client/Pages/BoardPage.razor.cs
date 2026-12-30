using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Pages;

public sealed partial class BoardPage : IDisposable
{
    // The board is to show other people's changes within 5 seconds, also after a connection comes back.
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan CheckPatience = TimeSpan.FromSeconds(2.5);

    private BoardDetail? _board;
    private string? _error;
    private string? _notice;
    private bool _offerReload;
    private DragItem? _dragged;
    private DragItem? _over;
    private bool _dragging;

    // One move at a time: a drop made before the last one was answered would send an old version.
    private readonly SemaphoreSlim _moves = new(1);
    private Guid? _openCard;
    private bool _showArchived;
    private bool _showMembers;
    private CardFilter _filter = new();
    private readonly BoardActions _actions;

    private readonly BoardSync _sync = new();
    private readonly Followers _followers = new();
    private readonly CancellationTokenSource _leaving = new();
    private long? _followed; // the revision the open windows have caught up with
    private bool _gone;
    private bool _signedOut;
    private readonly Drafts _drafts = new(); // of the forms on the board; the card dialog has its own
    private BoardDetail? _lastBoard;
    private TypedText[] _unsent = [];
    private string? _unsentWhy;

    public BoardPage() => _actions = new BoardActions(ReloadAsync, OfferReload);

    [Parameter]
    public Guid BoardId { get; set; }

    protected override void OnInitialized()
    {
        Api.SessionEnded = OnSessionEnded;
        _ = WatchAsync(_leaving.Token);
    }

    protected override Task OnParametersSetAsync()
    {
        (_board, _notice, _offerReload, _openCard) = (null, null, false, null);
        (_showArchived, _showMembers, _filter) = (false, false, new CardFilter());
        (_followed, _gone, _lastBoard, _unsent) = (null, false, null, []);
        _sync.Overtake();
        DragEnd();
        return LoadAsync();
    }

    public void Dispose()
    {
        _leaving.Cancel();
        Api.SessionEnded = null;
    }

    private async Task<bool> ReloadAsync(string? notice)
    {
        (_notice, _offerReload) = (notice, false);
        var answered = await LoadAsync();
        StateHasChanged();
        return answered;
    }

    private void OfferReload(string notice)
    {
        (_notice, _offerReload) = (notice, true);
        StateHasChanged();
    }

    private void OnSessionEnded()
    {
        if (_lastBoard is null)
        {
            // Nothing has been shown, so nothing can have been typed: go and sign in, as everywhere else.
            Navigation.NavigateTo(ReturnPath.SignIn(Navigation.ToBaseRelativePath(Navigation.Uri)), forceLoad: true);
            return;
        }

        _signedOut = true;
        StateHasChanged();
    }

    private async Task WatchAsync(CancellationToken leaving)
    {
        // A check that overruns is followed by the next one at once.
        using var timer = new PeriodicTimer(CheckInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(leaving))
            {
                try
                {
                    await CheckAsync();
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e); // and keep watching
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The page was left.
        }
    }

    /// <summary>Asks whether the board has changed, and brings the page up to date if so.</summary>
    private async Task CheckAsync()
    {
        if (_gone)
        {
            return;
        }

        var board = BoardId;
        var check = await Api.CheckAsync<BoardRevision>($"api/boards/{board}/revision", CheckPatience);
        if (board != BoardId || _leaving.IsCancellationRequested)
        {
            return;
        }

        var outcome = BoardSync.Read(check.Status, check.Value?.Revision, _board?.Revision);
        if (outcome is CheckOutcome.SignedOut or CheckOutcome.NoAnswer)
        {
            return;
        }

        if (outcome == CheckOutcome.Gone)
        {
            Gone();
            return;
        }

        _signedOut = false; // signed in again, in another tab
        if (outcome == CheckOutcome.Fetch)
        {
            await LoadAsync(background: true);
            StateHasChanged(); // the windows see the new board, such as a new role, before they are asked
        }

        if (_board is { } shown && shown.Revision != _followed && await _followers.RefreshAsync())
        {
            _followed = shown.Revision;
        }

        StateHasChanged();
    }

    /// <summary>
    /// Fetches the board again, after a change or to see other people's. False if the server did not answer.
    /// </summary>
    private async Task<bool> LoadAsync(bool background = false)
    {
        var board = BoardId;
        var ticket = _sync.Ask();
        var url = $"api/boards/{board}";
        var result = background
            ? await Api.CheckAsync<BoardDetail>(url, ApiClient.FetchPatience)
            : await Api.GetAsync<BoardDetail>(url);

        var answered = result.Ok || result.Status == HttpStatusCode.NotFound;

        // Nothing is replaced during a drag; what the page asks by itself also waits for a move to be over.
        var busy = _dragging || (background && _moves.CurrentCount == 0);
        if (board != BoardId || !_sync.Accepts(ticket, busy))
        {
            return answered;
        }

        if (result.Ok)
        {
            KeepStranded(result.Value);
            (_board, _lastBoard, _error) = (result.Value, result.Value, null);
        }
        else if (result.Status == HttpStatusCode.NotFound)
        {
            Gone();
        }
        else if (!background)
        {
            if (_board is null)
            {
                _error = result.Error;
            }
            else
            {
                _notice = result.Error; // keep showing what we had
            }
        }

        return answered;
    }

    /// <summary>The board was deleted, or the user is no longer on it.</summary>
    private void Gone()
    {
        KeepStranded(null);
        _gone = true;
        (_board, _error, _notice) = (null, ErrorMessages.Gone, null);
        DragEnd();
        StateHasChanged();
    }

    /// <summary>
    /// Takes the text of forms that the next board has no use for, before showing it removes them.
    /// </summary>
    private void KeepStranded(BoardDetail? next)
    {
        foreach (var typed in _drafts.Read())
        {
            if (Stranding.Why(next, typed.ListId) is { } why)
            {
                (_unsent, _unsentWhy) = ([.. _unsent, typed], why);
            }
        }
    }

    private void DismissUnsent() => _unsent = [];

    private Task<string?> AddListAsync(string name) =>
        _actions.RunAsync(Api.PostAsync($"api/boards/{BoardId}/lists", new ListNameRequest(name)));

    private void OpenCard(Guid cardId) => _openCard = cardId;

    private void CloseCard() => _openCard = null;

    private void DragStart() => _dragging = true;

    private void DragOver(FluentDragEventArgs<DragItem> e) => (_dragging, _dragged, _over) = (true, e.Source.Item, e.Target.Item);

    private void DragEnd() => (_dragging, _dragged, _over) = (false, null, null);

    private async Task DropAsync(FluentDragEventArgs<DragItem> e)
    {
        var (source, target) = (e.Source.Item, e.Target.Item);
        DragEnd();
        if (source.CardId is not { } moving)
        {
            return;
        }

        await _moves.WaitAsync();
        try
        {
            await MoveAsync(moving, target);
        }
        finally
        {
            _moves.Release();
        }
    }

    private async Task MoveAsync(Guid moving, DragItem target)
    {
        var seen = _board;
        var list = seen?.Lists.FirstOrDefault(l => l.Id == target.ListId);
        var card = seen?.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == moving);
        if (seen is null || list is null || card is null || target.CardId == moving)
        {
            return;
        }

        var before = DropPosition.Before([.. list.Cards.Select(c => c.Id)], moving, target.CardId);
        if (!DropPosition.Changes(seen, moving, list.Id, before))
        {
            return;
        }

        _board = DropPosition.Apply(seen, moving, list.Id, before);
        _sync.Overtake();
        StateHasChanged();

        var result = await Api.PostAsync($"api/cards/{moving}/move", new MoveCardRequest(card.Version, list.Id, before));
        if (!result.Ok)
        {
            _board = seen; // nothing was written
        }

        await _actions.RunCardChangeAsync(Task.FromResult(result));
    }
}
