using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public sealed partial class ArchivedCardsDialog : IDisposable
{
    private FluentDialog? _dialog;
    private ArchivedCard[]? _cards;
    private string? _error;
    private IDisposable? _following;

    [CascadingParameter]
    public Followers Followers { get; set; } = null!;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter]
    public EventCallback OnClosed { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    protected override Task OnInitializedAsync()
    {
        _following = Followers.Follow(RefreshAsync);
        return LoadAsync();
    }

    public void Dispose() => _following?.Dispose();

    private async Task<bool> RefreshAsync()
    {
        var result = await Api.CheckAsync<ArchivedCard[]>($"api/boards/{Board.Id}/archived-cards", ApiClient.FetchPatience);
        if (result.Value is { } cards)
        {
            _cards = cards; // a message about something refused stays
            StateHasChanged();
        }

        return result.Ok;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await _dialog!.ShowAsync();
        }
    }

    private async Task LoadAsync()
    {
        var result = await Api.GetAsync<ArchivedCard[]>($"api/boards/{Board.Id}/archived-cards");
        (_cards, _error) = (result.Value ?? _cards, result.Error);
    }

    private async Task ReloadAsync()
    {
        await Actions.ReloadAsync();
        await LoadAsync();
    }

    private async Task RestoreAsync(ArchivedCard card)
    {
        var result = await Api.PostAsync($"api/cards/{card.Id}/restore", new CardVersionRequest(card.Version));
        if (result.Ok)
        {
            await ReloadAsync();
        }
        else
        {
            _error = result.Error; // nothing was written; "Reload" brings this window and the board up to date
        }
    }

    private async Task CloseAsync()
    {
        await _dialog!.HideAsync();
        await OnClosed.InvokeAsync();
    }

    private async Task OnStateChangeAsync(DialogEventArgs e)
    {
        if (e.State == DialogState.Closed)
        {
            await OnClosed.InvokeAsync();
        }
    }
}
