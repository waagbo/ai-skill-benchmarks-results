using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Pages;

public partial class BoardPage
{
    private BoardDetail? _board;
    private string? _error;
    private string? _notice;
    private bool _offerReload;
    private DragItem? _dragged;
    private DragItem? _over;

    // One move at a time: a drop made before the last one was answered would send an old version.
    private readonly SemaphoreSlim _moves = new(1);
    private Guid? _openCard;
    private bool _showArchived;
    private bool _showMembers;
    private CardFilter _filter = new();
    private readonly BoardActions _actions;

    public BoardPage() => _actions = new BoardActions(ReloadAsync, OfferReload);

    [Parameter]
    public Guid BoardId { get; set; }

    protected override Task OnParametersSetAsync()
    {
        (_board, _notice, _offerReload, _openCard) = (null, null, false, null);
        (_showArchived, _showMembers, _filter) = (false, false, new CardFilter());
        return LoadAsync();
    }

    private async Task ReloadAsync(string? notice)
    {
        (_notice, _offerReload) = (notice, false);
        await LoadAsync();
        StateHasChanged();
    }

    private void OfferReload(string notice)
    {
        (_notice, _offerReload) = (notice, true);
        StateHasChanged();
    }

    /// <summary>Fetches the board again, after a change or to see other people's.</summary>
    private async Task LoadAsync()
    {
        var result = await Api.GetAsync<BoardDetail>($"api/boards/{BoardId}");
        if (result.Ok)
        {
            (_board, _error) = (result.Value, null);
        }
        else if (result.Status == HttpStatusCode.NotFound || _board is null)
        {
            (_board, _error) = (null, result.Error);
        }
        else
        {
            _notice = result.Error; // keep showing what we had
        }
    }

    private Task<string?> AddListAsync(string name) =>
        _actions.RunAsync(Api.PostAsync($"api/boards/{BoardId}/lists", new ListNameRequest(name)));

    private void OpenCard(Guid cardId) => _openCard = cardId;

    private void CloseCard() => _openCard = null;

    private void DragOver(FluentDragEventArgs<DragItem> e) => (_dragged, _over) = (e.Source.Item, e.Target.Item);

    private void DragEnd() => (_dragged, _over) = (null, null);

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
        StateHasChanged();

        var result = await Api.PostAsync($"api/cards/{moving}/move", new MoveCardRequest(card.Version, list.Id, before));
        if (!result.Ok)
        {
            _board = seen; // nothing was written
        }

        await _actions.RunCardChangeAsync(Task.FromResult(result));
    }
}
