using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Pages;

public partial class Overview
{
    private BoardSummary[]? _boards;
    private string? _error;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        var result = await Api.GetAsync<BoardSummary[]>("api/boards");
        (_boards, _error) = (result.Value ?? _boards, result.Error);
    }

    private async Task<string?> CreateAsync(string name)
    {
        var result = await Api.PostAsync<BoardSummary>("api/boards", new CreateBoardRequest(name));
        if (result.Ok)
        {
            await LoadAsync();
            StateHasChanged();
        }

        return result.Error;
    }
}
