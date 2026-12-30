using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class ArchivedCardsDialog
{
    private FluentDialog? _dialog;
    private ArchivedCard[]? _cards;
    private string? _error;

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter]
    public EventCallback OnClosed { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    protected override Task OnInitializedAsync() => LoadAsync();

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
