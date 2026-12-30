using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.JSInterop;
using TaskBoard.Client.Services;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Pages;

public partial class BoardPage : IAsyncDisposable
{
    [Parameter] public Guid BoardId { get; set; }

    [Inject] private ApiClient Api { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private BoardDto? board;
    private bool missing;
    private string? error;
    private string announcement = "";
    private readonly DateOnly today = DateOnly.FromDateTime(DateTime.Now);

    private string? textFilter;
    private readonly HashSet<Guid> labelFilter = [];

    private Guid? openCard;
    private bool showMembers;

    private Guid? renaming;
    private Guid? addingCardTo;
    private bool addingList;
    private string? renameName;
    private string? newCardTitle;
    private string? newListName;
    private FluentTextInput? renameInput;
    private FluentTextInput? cardInput;
    private FluentTextInput? listInput;
    private Func<FluentTextInput?>? focusNext;
    private Guid? focusCard;
    private readonly SubmitOnce listForm = new();
    private readonly SubmitOnce renameForm = new();
    private readonly SubmitOnce cardForm = new();

    // Changes are sent one at a time, so their answers cannot arrive in the wrong order.
    private readonly SemaphoreSlim sending = new(1, 1);

    private Guid? dragged;
    private ElementReference listsElement;
    private ElementReference attachedTo;
    private IJSObjectReference? boardModule;
    private IJSObjectReference? boardScript;

    protected override async Task OnParametersSetAsync()
    {
        if (board?.Id != BoardId)
        {
            board = null;
            missing = false;
            error = null;
            labelFilter.Clear();
            textFilter = null;
            openCard = null;
            showMembers = false;
            await LoadAsync();
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        // The lists element appears once the board has loaded.
        if (board is not null && listsElement.Id != attachedTo.Id)
        {
            attachedTo = listsElement;
            boardModule ??= await JS.InvokeAsync<IJSObjectReference>("import", "./js/board.js");
            await DetachAsync();
            boardScript = await boardModule.InvokeAsync<IJSObjectReference>("attach", listsElement);
        }

        if (focusCard is { } cardId && boardScript is not null)
        {
            focusCard = null;
            await boardScript.InvokeVoidAsync("focusCard", cardId.ToString());
        }

        if (focusNext?.Invoke() is { } input)
        {
            focusNext = null;
            await input.FocusAsync();
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            board = await Api.GetAsync<BoardDto>($"api/boards/{BoardId}");
            labelFilter.IntersectWith(board.Labels.Select(l => l.Id));
        }
        catch (ApiException e) when (e.Status == HttpStatusCode.NotFound)
        {
            board = null;
            missing = true;
        }
        catch (ApiException e)
        {
            error = e.Message;
        }

        StateHasChanged();
    }

    /// <summary>Sends a change, then shows what the server now holds, whether it took the change or not.</summary>
    private async Task<bool> ChangeAsync(Func<Task> change)
    {
        await sending.WaitAsync();
        try
        {
            error = null;
            var done = true;
            try
            {
                await change();
            }
            catch (ApiException e)
            {
                error = e.Message;
                done = false;
            }

            await LoadAsync();
            return done;
        }
        finally
        {
            sending.Release();
        }
    }

    private List<CardSummaryDto> Visible(ListDto list) =>
        list.Cards.Where(card => CardFilter.Matches(card, textFilter, labelFilter)).ToList();

    private void ToggleLabel(Guid labelId)
    {
        if (!labelFilter.Remove(labelId))
        {
            labelFilter.Add(labelId);
        }
    }

    private void StartAddList()
    {
        newListName = null;
        addingList = true;
        focusNext = () => listInput;
    }

    // A change can wait its turn behind others, and the form may have been reused by then.
    // So each submit takes the text now, and closes only its own form.
    private Task AddListAsync() => listForm.RunAsync(async () =>
    {
        var request = new CreateListRequest(newListName ?? "");
        if (await ChangeAsync(() => Api.PostAsync($"api/boards/{BoardId}/lists", request)))
        {
            addingList = false;
        }
    });

    private void StartRename(ListDto list)
    {
        renaming = list.Id;
        renameName = list.Name;
        focusNext = () => renameInput;
    }

    private Task RenameListAsync(Guid listId) => renameForm.RunAsync(async () =>
    {
        var request = new RenameListRequest(renameName ?? "");
        if (await ChangeAsync(() => Api.PutAsync($"api/boards/{BoardId}/lists/{listId}", request))
            && renaming == listId)
        {
            renaming = null;
        }
    });

    private async Task MoveListAsync(Guid listId, int step)
    {
        var list = board!.Lists.Single(l => l.Id == listId);
        var index = board.Lists.IndexOf(list) + step;
        Ordering.PlaceAt(board.Lists, list, index);
        announcement = $"Moved list {list.Name} to position {board.Lists.IndexOf(list) + 1} of {board.Lists.Count}.";
        await ChangeAsync(() => Api.PutAsync($"api/boards/{BoardId}/lists/{listId}/position", new MoveListRequest(index)));
    }

    private void StartAddCard(Guid listId)
    {
        newCardTitle = null;
        addingCardTo = listId;
        focusNext = () => cardInput;
    }

    private Task AddCardAsync(Guid listId) => cardForm.RunAsync(async () =>
    {
        var request = new CreateCardRequest(newCardTitle ?? "");
        if (await ChangeAsync(() => Api.PostAsync($"api/boards/{BoardId}/lists/{listId}/cards", request))
            && addingCardTo == listId)
        {
            addingCardTo = null;
        }
    });

    private Task MoveUpAsync(ListDto list, Guid cardId)
    {
        var shown = Visible(list);
        var index = shown.FindIndex(c => c.Id == cardId);
        return index > 0 ? MoveFromMenuAsync(cardId, list.Id, shown[index - 1].Id) : Task.CompletedTask;
    }

    private Task MoveDownAsync(ListDto list, Guid cardId)
    {
        var shown = Visible(list);
        var index = shown.FindIndex(c => c.Id == cardId);
        if (index < 0 || index == shown.Count - 1)
        {
            return Task.CompletedTask;
        }

        // Just past the next card on screen, even when the filter hides cards after it.
        var after = list.Cards.FindIndex(c => c.Id == shown[index + 1].Id) + 1;
        return MoveFromMenuAsync(cardId, list.Id, after < list.Cards.Count ? list.Cards[after].Id : null);
    }

    private async Task MoveFromMenuAsync(Guid cardId, Guid listId, Guid? beforeCardId)
    {
        await MoveCardAsync(cardId, listId, beforeCardId);
        focusCard = cardId;
        StateHasChanged();
    }

    private Task DroppedAsync(FluentDragEventArgs<DragItem> drop)
    {
        dragged = null;
        if (drop.Source?.Item?.CardId is not { } cardId || drop.Target?.Item is not { } target
            || target.CardId == cardId || board?.Lists.FirstOrDefault(l => l.Id == target.ListId) is not { } list)
        {
            return Task.CompletedTask;
        }

        return MoveCardAsync(cardId, list.Id, CardDrop.Before(list.Cards, cardId, target.CardId));
    }

    private async Task MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId)
    {
        var source = board?.Lists.FirstOrDefault(l => l.Cards.Any(c => c.Id == cardId));
        var target = board?.Lists.FirstOrDefault(l => l.Id == listId);
        if (source is null || target is null || beforeCardId == cardId)
        {
            return;
        }

        // Show the move at once; the reload afterwards corrects it if the server refuses.
        var card = source.Cards.Single(c => c.Id == cardId);
        source.Cards.Remove(card);
        Ordering.PlaceBefore(target.Cards, card, target.Cards.FirstOrDefault(c => c.Id == beforeCardId));
        announcement =
            $"Moved {card.Title} to {target.Name}, position {target.Cards.IndexOf(card) + 1} of {target.Cards.Count}.";
        StateHasChanged();

        await ChangeAsync(() => Api.PutAsync(
            $"api/boards/{BoardId}/cards/{cardId}/position", new MoveCardRequest(listId, beforeCardId)));
    }

    private async Task CardClosedAsync(bool changed)
    {
        openCard = null;
        if (changed)
        {
            await LoadAsync();
        }
    }

    private async Task DetachAsync()
    {
        if (boardScript is not null)
        {
            await boardScript.InvokeVoidAsync("detach");
            await boardScript.DisposeAsync();
            boardScript = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await DetachAsync();
        if (boardModule is not null)
        {
            await boardModule.DisposeAsync();
        }
    }
}
