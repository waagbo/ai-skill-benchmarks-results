using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using TaskBoard.Client.Services;
using TaskBoard.Shared;

namespace TaskBoard.Client.Components;

/// <summary>Edits a draft of one card. Nothing is stored until Save.</summary>
public partial class CardDialog
{
    private sealed class Item
    {
        public string Text { get; set; } = "";
        public bool Done { get; set; }
        public bool Editing { get; set; }
    }

    [Parameter] public BoardDto Board { get; set; } = default!;
    [Parameter] public Guid CardId { get; set; }

    private CardDto? _card;
    private string? _error;
    private bool _busy;
    private string? _title;
    private string? _description;
    private DateOnly? _due;
    private ListDto? _list;
    private HashSet<Guid> _labels = [];
    private HashSet<Guid> _assignees = [];
    private List<Item> _items = [];
    private bool _pickLabels;
    private bool _pickMembers;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var card = await Api.GetAsync<CardDto>($"api/cards/{CardId}");
            (_title, _description, _due) = (card.Title, card.Description, card.DueDate);
            _list = Board.Lists.FirstOrDefault(l => l.Id == card.ListId);
            _labels = [.. card.LabelIds];
            _assignees = [.. card.AssigneeIds];
            _items = [.. card.Checklist.Select(i => new Item { Text = i.Text, Done = i.Done })];
            _card = card;
        }
        catch (ApiException e)
        {
            _error = e.Message;
        }
    }

    // The footer is part of the body, so the dialog has no header or footer of its own.
    protected override void OnInitializeDialog(Microsoft.FluentUI.AspNetCore.Components.DialogOptionsHeader header,
        Microsoft.FluentUI.AspNetCore.Components.DialogOptionsFooter footer)
    {
    }

    /// <summary>The dialog draws its own buttons; this covers actions raised by the dialog itself.</summary>
    protected override Task OnActionClickedAsync(bool primary) => primary ? SaveAsync() : CancelDialogAsync();

    private static void EndEditOnEnter(KeyboardEventArgs e, Item item)
    {
        if (e.Key == "Enter")
        {
            item.Editing = false;
        }
    }

    private Task<bool> AddItemAsync(string text)
    {
        if (_items.Count >= Limits.ChecklistItems)
        {
            _error = $"A checklist can have at most {Limits.ChecklistItems} items.";
            return Task.FromResult(false);
        }

        _items.Add(new Item { Text = text });
        StateHasChanged();
        return Task.FromResult(true);
    }

    private static void Set(HashSet<Guid> set, Guid id, bool on)
    {
        if (on)
        {
            set.Add(id);
        }
        else
        {
            set.Remove(id);
        }
    }

    private Task SaveAsync() => SubmitAsync(() =>
    {
        // The list is only sent when it was changed here, so that saving does not undo a move made by someone else.
        Guid? listId = _list is { } list && list.Id != _card!.ListId ? list.Id : null;
        return Api.PutAsync($"api/cards/{CardId}", new UpdateCardRequest(
            _title ?? "",
            _description ?? "",
            _due,
            listId,
            [.. _labels],
            [.. _assignees],
            // An item that was emptied while editing is removed.
            [.. _items.Where(i => !string.IsNullOrWhiteSpace(i.Text)).Select(i => new ChecklistItemDto(i.Text, i.Done))],
            _card!.Version));
    });

    private Task RemoveAsync() => SubmitAsync(() => Api.DeleteAsync($"api/cards/{CardId}"));

    private async Task SubmitAsync(Func<Task> send)
    {
        (_busy, _error) = (true, null);
        try
        {
            await send();
            await CloseDialogAsync();
        }
        catch (ApiException e)
        {
            _error = e.Message;
        }
        finally
        {
            _busy = false;
        }
    }

    private Task CloseDialogAsync() => DialogInstance.CloseAsync();

    private Task CancelDialogAsync() => DialogInstance.CancelAsync();
}
