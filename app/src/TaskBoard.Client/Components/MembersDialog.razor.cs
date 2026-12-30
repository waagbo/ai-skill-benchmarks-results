using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

public sealed partial class MembersDialog : IDisposable
{
    private FluentDialog? _dialog;
    private string _email = "";
    private int _round; // a new input after each add: a focused one keeps showing its old text
    private string? _error;
    private bool _confirming;
    private IDisposable? _draft;

    [CascadingParameter]
    public Drafts Drafts { get; set; } = null!;
    private BoardRole _role = BoardRole.Editor;
    private int _refused; // a new select after a refusal: it would go on showing the role that was chosen
    private static readonly BoardRole[] Assignable = [BoardRole.Editor, BoardRole.Viewer];

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [Parameter]
    public EventCallback OnClosed { get; set; }

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    private bool IsOwner => Board.Role == BoardRole.Owner;

    protected override void OnInitialized() => _draft = Drafts.Add("Email address", () => _email);

    public void Dispose() => _draft?.Dispose();

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            await _dialog!.ShowAsync();
        }
    }

    private async Task AddAsync()
    {
        if (await ApplyAsync(Api.PostAsync($"api/boards/{Board.Id}/members", new AddMemberRequest(_email, _role))))
        {
            (_email, _role) = ("", BoardRole.Editor);
            _round++;
        }
    }

    private Task RemoveAsync(MemberDto member) => ApplyAsync(Api.DeleteAsync($"api/boards/{Board.Id}/members/{member.UserId}"));

    private async Task ChangeAsync(MemberDto member, BoardRole role)
    {
        if (role != member.Role
            && !await ApplyAsync(Api.PutAsync($"api/boards/{Board.Id}/members/{member.UserId}", new ChangeRoleRequest(role))))
        {
            _refused++;
        }
    }

    private Task OnEmailKeyDownAsync(KeyboardEventArgs e) =>
        e.Key == "Enter" && !string.IsNullOrWhiteSpace(_email) ? AddAsync() : Task.CompletedTask;

    private async Task DeleteBoardAsync()
    {
        _confirming = false;
        var result = await Api.DeleteAsync($"api/boards/{Board.Id}");
        if (result.Ok)
        {
            Navigation.NavigateTo("");
        }
        else
        {
            _error = result.Error;
            await Actions.ReloadAsync(result.Error);
        }
    }

    private async Task<bool> ApplyAsync(Task<ApiResult<Nothing>> change)
    {
        var result = await change;
        _error = result.Error;
        if (result.Ok || result.Status == HttpStatusCode.NotFound)
        {
            // Also after "not found": the board may no longer be ours, and the page says so.
            await Actions.ReloadAsync(result.Error);
        }

        return result.Ok;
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
