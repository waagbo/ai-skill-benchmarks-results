using System.Net;
using Microsoft.AspNetCore.Components;
using TaskBoard.Client.Services;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Components;

/// <summary>The comments of the open card. Writing one is separate from Save and Cancel.</summary>
public sealed partial class CardComments : IDisposable
{
    private CommentDto[]? _comments;
    private string _text = "";
    private int _round; // a new input after each comment: a focused one keeps showing its old text
    private string? _error;
    private bool _busy;
    private Guid? _confirming;
    private IDisposable? _following;
    private IDisposable? _draft;

    [CascadingParameter]
    public Followers Followers { get; set; } = null!;

    [CascadingParameter]
    public Drafts Drafts { get; set; } = null!;

    [Parameter, EditorRequired]
    public Guid CardId { get; set; }

    [Parameter, EditorRequired]
    public BoardDetail Board { get; set; } = null!;

    [CascadingParameter]
    public BoardActions Actions { get; set; } = null!;

    protected override Task OnInitializedAsync()
    {
        _following = Followers.Follow(RefreshAsync);
        _draft = Drafts.Add("New comment", () => _text);
        return LoadAsync();
    }

    public void Dispose()
    {
        _following?.Dispose();
        _draft?.Dispose();
    }

    /// <summary>The board has changed: comments may have been written or deleted.</summary>
    private async Task<bool> RefreshAsync()
    {
        var result = await Api.CheckAsync<CommentDto[]>($"api/cards/{CardId}/comments", ApiClient.FetchPatience);
        if (result.Value is { } comments)
        {
            _comments = comments;
            StateHasChanged();
        }

        return result.Ok || result.Status == HttpStatusCode.NotFound; // an archived card is the dialog's to report
    }

    private async Task LoadAsync()
    {
        // Not use of the session: this also runs when someone else's change swaps the card's view.
        var result = await Api.CheckAsync<CommentDto[]>($"api/cards/{CardId}/comments", ApiClient.FetchPatience);
        (_comments, _error) = (result.Value ?? _comments, result.Error);
    }

    private async Task SubmitAsync()
    {
        if (_busy || string.IsNullOrWhiteSpace(_text))
        {
            return;
        }

        if (await ApplyAsync(Api.PostAsync($"api/cards/{CardId}/comments", new AddCommentRequest(_text))))
        {
            _text = "";
            _round++;
        }
    }

    private Task DeleteAsync(Guid comment)
    {
        _confirming = null;
        return ApplyAsync(Api.DeleteAsync($"api/comments/{comment}"));
    }

    private async Task<bool> ApplyAsync(Task<ApiResult<Nothing>> change)
    {
        _busy = true;
        var result = await change;
        var refused = result.Status is HttpStatusCode.NotFound or HttpStatusCode.Forbidden;
        if (result.Ok || refused)
        {
            await LoadAsync();
            await Actions.ReloadAsync(); // the board shows the count, and may no longer be ours to change
        }

        _error = result.Error;
        _busy = false;
        return result.Ok;
    }
}
