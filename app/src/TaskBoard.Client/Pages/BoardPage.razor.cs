using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Components;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.Client.Pages;

public partial class BoardPage
{
    /// <summary>A card, or with no card the list itself.</summary>
    public record DropTarget(Guid ListId, Guid? CardId);

    [Parameter] public Guid BoardId { get; set; }

    private BoardDto? _board;
    private bool _missing;
    private string? _error;
    private string? _textFilter;
    private readonly HashSet<Guid> _labelFilter = [];
    private Guid? _renaming;
    private string? _newName;
    private readonly Dictionary<Guid, FluentButton> _cardMenus = [];
    private Guid? _focusCard;

    protected override async Task OnParametersSetAsync()
    {
        if (_board?.Id != BoardId)
        {
            (_board, _missing, _error, _textFilter, _renaming) = (null, false, null, null, null);
            _labelFilter.Clear();
            await LoadAsync();
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            _board = await Api.GetAsync<BoardDto>($"api/boards/{BoardId}");
        }
        catch (ApiException e) when (e.Status == HttpStatusCode.NotFound)
        {
            (_board, _missing) = (null, true);
        }
        catch (ApiException e)
        {
            _error = e.Message;
        }
    }

    /// <summary>Sends a change and shows what the server has afterwards, whether or not it worked.</summary>
    private async Task<bool> ChangeAsync(Func<Task> change)
    {
        _error = null;
        var succeeded = false;
        try
        {
            await change();
            succeeded = true;
        }
        catch (ApiException e)
        {
            _error = e.Message;
        }

        await LoadAsync();
        StateHasChanged();
        return succeeded;
    }

    private bool Matches(CardDto card)
    {
        var text = _textFilter?.Trim();
        return (string.IsNullOrEmpty(text)
                || card.Title.Contains(text, StringComparison.CurrentCultureIgnoreCase)
                || card.Description.Contains(text, StringComparison.CurrentCultureIgnoreCase))
            && (_labelFilter.Count == 0 || card.LabelIds.Any(_labelFilter.Contains));
    }

    private void ToggleLabel(Guid id)
    {
        if (!_labelFilter.Remove(id))
        {
            _labelFilter.Add(id);
        }
    }

    private Task<bool> AddListAsync(string name) =>
        ChangeAsync(() => Api.PostAsync($"api/boards/{BoardId}/lists", new NameRequest(name)));

    private Task<bool> AddCardAsync(Guid listId, string title) =>
        ChangeAsync(() => Api.PostAsync($"api/lists/{listId}/cards", new CreateCardRequest(title)));

    private void StartRename(ListDto list) => (_renaming, _newName) = (list.Id, list.Name);

    private void CancelRename(KeyboardEventArgs e)
    {
        if (e.Key == "Escape")
        {
            _renaming = null;
        }
    }

    private async Task RenameAsync(ListDto list)
    {
        if (await ChangeAsync(() => Api.PutAsync($"api/lists/{list.Id}", new NameRequest(_newName ?? ""))))
        {
            _renaming = null;
        }
    }

    private Task MoveListAsync(ListDto list, int index) =>
        ChangeAsync(() => Api.PostAsync($"api/lists/{list.Id}/move", new MoveListRequest(index)));

    private Task MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId) =>
        ChangeAsync(() => Api.PostAsync($"api/cards/{cardId}/move", new MoveCardRequest(listId, beforeCardId)));

    /// <summary>Keeps keyboard users on the card they moved.</summary>
    private async Task MoveFromMenuAsync(Guid cardId, Guid listId, Guid? beforeCardId)
    {
        await MoveCardAsync(cardId, listId, beforeCardId);
        _focusCard = cardId;
        StateHasChanged();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusCard is { } id && _cardMenus.TryGetValue(id, out var button))
        {
            _focusCard = null;
            await button.FocusAsync();
        }
    }

    private static Guid? CardAfter(ListDto list, Guid cardId) =>
        list.Cards.SkipWhile(c => c.Id != cardId).Skip(1).FirstOrDefault()?.Id;

    private async Task DropAsync(FluentDragEventArgs<DropTarget> e)
    {
        if (e.Source?.Item is not { CardId: { } cardId } source || e.Target?.Item is not { } target || target.CardId == cardId)
        {
            return;
        }

        var list = _board!.Lists.Single(l => l.Id == target.ListId);
        var before = target.CardId;

        // Dragging downwards within a list puts the card after the one it is dropped on, otherwise before it.
        if (before is { } targetId && source.ListId == target.ListId)
        {
            var ids = list.Cards.Select(c => c.Id).ToList();
            if (ids.IndexOf(cardId) < ids.IndexOf(targetId))
            {
                before = CardAfter(list, targetId);
            }
        }

        await MoveCardAsync(cardId, target.ListId, before);
    }

    private async Task OpenCardAsync(Guid cardId)
    {
        _error = null;
        var result = await Dialogs.ShowDialogAsync<CardDialog>(options =>
        {
            options.Modal = true;
            options.Width = "880px";
            options.Parameters.Add(nameof(CardDialog.Board), _board!);
            options.Parameters.Add(nameof(CardDialog.CardId), cardId);
        });

        // Also after cancelling: the dialog may have found that the card changed or is gone.
        if (result is not null)
        {
            await LoadAsync();
        }
    }

    private async Task OpenMembersAsync()
    {
        await Dialogs.ShowDialogAsync<MembersDialog>(options =>
        {
            options.Modal = true;
            options.Width = "520px";
            options.Parameters.Add(nameof(MembersDialog.BoardId), BoardId);
        });
        await LoadAsync();
    }
}
