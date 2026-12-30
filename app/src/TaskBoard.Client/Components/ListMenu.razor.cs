using Microsoft.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public partial class ListMenu
{
    private readonly string _trigger = $"list-menu-{Guid.NewGuid():N}";

    [Parameter, EditorRequired]
    public ListDto List { get; set; } = null!;

    [Parameter]
    public bool IsFirst { get; set; }

    [Parameter]
    public bool IsLast { get; set; }

    [Parameter]
    public EventCallback OnRename { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    private Task MoveAsync(ListDirection direction) =>
        ReportAsync(Api.PostAsync($"api/lists/{List.Id}/move", new MoveListRequest(direction)));

    private Task RemoveAsync() => ReportAsync(Api.DeleteAsync($"api/lists/{List.Id}"));

    /// <summary>A menu has no form to show a failure in, so it goes above the board.</summary>
    private async Task ReportAsync(Task<ApiResult<Nothing>> change)
    {
        if (await Actions.RunAsync(change) is { } error)
        {
            await Actions.ReloadAsync(error);
        }
    }
}
