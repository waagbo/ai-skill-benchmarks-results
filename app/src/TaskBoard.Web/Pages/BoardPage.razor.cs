using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using TaskBoard.Shared;
using TaskBoard.Web.Components;
using TaskBoard.Web.Services;

namespace TaskBoard.Web.Pages;

public partial class BoardPage
{
    /// <summary>What is being dragged, or dropped on. A null card means the end of the list.</summary>
    public record DragItem(Guid ListId, Guid? CardId);

    private BoardDto? _board;
    private string? _error;
    private string _announcement = "";
    private string? _textFilter;
    private readonly HashSet<Guid> _labelFilter = [];

    private Guid? _addingCardTo;
    private string? _newCardTitle;
    private int _cardFormVersion;
    private bool _addingList;
    private string? _newListName;
    private Guid? _renaming;
    private string? _renameText;
    private bool _busy;

    private Guid? _focusCard;
    private IJSObjectReference? _module;

    [Parameter] public Guid BoardId { get; set; }

    private string Url => $"api/boards/{BoardId}";

    protected override async Task OnParametersSetAsync()
    {
        _board = null;
        _error = null;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        try { _board = await Api.GetAsync<BoardDto>(Url); }
        catch (ApiException e)
        {
            _board = null;
            _error = e.Status == HttpStatusCode.NotFound ? "There is no such board, or you are not a member of it." : e.Message;
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // Moving a card re-creates its element, so put the keyboard focus back.
        if (_focusCard is { } id)
        {
            _focusCard = null;
            _module ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/focus.js");
            await _module.InvokeVoidAsync("focusById", $"card-{id}");
        }
    }

    /// <summary>Applies a change. The server answers with the whole board; on failure we fetch what is really there.</summary>
    private async Task<bool> ChangeAsync(Func<Task<BoardDto>> change)
    {
        _error = null;
        try
        {
            _board = await change();
            return true;
        }
        catch (ApiException e)
        {
            await ReloadAsync();
            _error = e.Message;
            return false;
        }
    }

    private List<CardDto> Visible(ListDto list)
    {
        var text = _textFilter?.Trim();
        return [.. list.Cards.Where(c =>
            (string.IsNullOrEmpty(text)
                || c.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase)
                || c.Description.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            && (_labelFilter.Count == 0 || c.LabelIds.Any(_labelFilter.Contains)))];
    }

    private void ToggleLabel(Guid id)
    {
        if (!_labelFilter.Remove(id)) _labelFilter.Add(id);
    }

    // Lists

    private async Task AddListAsync()
    {
        if (_busy || string.IsNullOrWhiteSpace(_newListName)) return;
        _busy = true;
        if (await ChangeAsync(() => Api.PostAsync<BoardDto>($"{Url}/lists", new NameRequest(_newListName))))
            (_addingList, _newListName) = (false, null);
        _busy = false;
    }

    private void StartRename(ListDto list) => (_renaming, _renameText) = (list.Id, list.Name);

    private async Task RenameListAsync(ListDto list)
    {
        if (string.IsNullOrWhiteSpace(_renameText)) return;
        if (await ChangeAsync(() => Api.PutAsync<BoardDto>($"{Url}/lists/{list.Id}", new NameRequest(_renameText))))
            _renaming = null;
    }

    private Task MoveListAsync(ListDto list, int index) =>
        ChangeAsync(() => Api.PostAsync<BoardDto>($"{Url}/lists/{list.Id}/move", new MoveListRequest(index)));

    // Cards

    private void StartAddCard(ListDto list) => (_addingCardTo, _newCardTitle) = (list.Id, null);

    private async Task AddCardAsync(ListDto list)
    {
        if (_busy || string.IsNullOrWhiteSpace(_newCardTitle)) return;
        _busy = true;
        if (await ChangeAsync(() => Api.PostAsync<BoardDto>($"{Url}/lists/{list.Id}/cards", new NameRequest(_newCardTitle))))
        {
            // The form stays open for the next card.
            _newCardTitle = null;
            _cardFormVersion++;
        }
        _busy = false;
    }

    private Task<bool> MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId) =>
        ChangeAsync(() => Api.PostAsync<BoardDto>($"{Url}/cards/{cardId}/move", new MoveCardRequest(listId, beforeCardId)));

    private async Task DropAsync(FluentDragEventArgs<DragItem> e)
    {
        var source = e.Source?.Item;
        var target = e.Target?.Item;
        if (source?.CardId is not { } cardId || target is null || target.CardId == cardId) return;

        var before = target.CardId;
        // Dragging downwards within a list lands after the card it is dropped on, as the pointer suggests.
        if (before is { } over && source.ListId == target.ListId)
        {
            var ids = _board!.Lists.Single(l => l.Id == target.ListId).Cards.Select(c => c.Id).ToList();
            if (ids.IndexOf(cardId) < ids.IndexOf(over)) before = ids.ElementAtOrDefault(ids.IndexOf(over) + 1) is var next && next != Guid.Empty ? next : null;
        }
        await MoveCardAsync(cardId, target.ListId, before);
    }

    private async Task CardKeyAsync(KeyboardEventArgs e, ListDto list, CardDto card)
    {
        if (!e.AltKey)
        {
            if (e.Key is "Enter" or " ") await OpenCardAsync(list, card);
            return;
        }

        var visible = Visible(list);
        var index = visible.FindIndex(c => c.Id == card.Id);
        var listIndex = _board!.Lists.FindIndex(l => l.Id == list.Id);
        ListDto target = list;
        Guid? before;
        switch (e.Key)
        {
            case "ArrowUp" when index > 0:
                before = visible[index - 1].Id;
                break;
            case "ArrowDown" when index < visible.Count - 1:
                before = index + 2 < visible.Count ? visible[index + 2].Id : null;
                break;
            case "ArrowLeft" when listIndex > 0:
            case "ArrowRight" when listIndex < _board.Lists.Count - 1:
                target = _board.Lists[listIndex + (e.Key == "ArrowLeft" ? -1 : 1)];
                before = Visible(target).ElementAtOrDefault(index)?.Id;
                break;
            default:
                return;
        }

        if (await MoveCardAsync(card.Id, target.Id, before))
        {
            var moved = Visible(_board!.Lists.Single(l => l.Id == target.Id));
            _announcement = $"{card.Title} moved to {target.Name}, position {moved.FindIndex(c => c.Id == card.Id) + 1} of {moved.Count}.";
            _focusCard = card.Id;
        }
    }

    // Dialogs

    private async Task OpenCardAsync(ListDto list, CardDto card)
    {
        var result = await Dialogs.ShowDialogAsync<CardDialog>(options =>
        {
            options.Modal = true;
            options.Width = "min(1020px, 96vw)";
            options.Parameters.Add(nameof(CardDialog.Board), _board!);
            options.Parameters.Add(nameof(CardDialog.List), list);
            options.Parameters.Add(nameof(CardDialog.Card), card);
        });
        // Labels may have been added even when the card edit was cancelled, so always fetch.
        await ReloadAsync();
        _focusCard = card.Id;
    }

    private async Task ShowMembersAsync()
    {
        await Dialogs.ShowDialogAsync<MembersDialog>(options =>
        {
            options.Modal = true;
            options.Header.Title = "Members";
            options.Parameters.Add(nameof(MembersDialog.Board), _board!);
        });
        await ReloadAsync();
    }

    private async Task ShowArchiveAsync()
    {
        await Dialogs.ShowDialogAsync<ArchiveDialog>(options =>
        {
            options.Modal = true;
            options.Header.Title = "Archived cards";
            options.Parameters.Add(nameof(ArchiveDialog.BoardId), BoardId);
        });
        await ReloadAsync();
    }

    private async Task DeleteBoardAsync()
    {
        var answer = await Dialogs.ShowConfirmationAsync(
            $"Delete “{_board!.Name}”? It disappears for all its members.", "Delete board", "Delete", "Cancel");
        if (answer.Cancelled) return;
        try
        {
            await Api.DeleteAsync<object>(Url);
            Navigation.NavigateTo("");
        }
        catch (ApiException e) { _error = e.Message; }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null) return;
        try { await _module.DisposeAsync(); }
        catch (JSDisconnectedException) { }
    }
}
