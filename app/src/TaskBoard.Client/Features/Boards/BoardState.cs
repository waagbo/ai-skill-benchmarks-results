using System.Net;
using System.Security.Claims;
using TaskBoard.Contracts.Boards;
using TaskBoard.Contracts.Cards;
using TaskBoard.Contracts.Labels;
using TaskBoard.Contracts.Lists;
using TaskBoard.Rules;

namespace TaskBoard.Client.Features.Boards;

/// <summary>
/// The open board, cascaded by <c>BoardPage</c> to every part of the screen. Parts that change something do so
/// through <see cref="ChangeAsync"/>, so that the screen shows what is stored.
/// </summary>
public sealed class BoardState(BoardDetails board, Func<Task> reload)
{
    public BoardDetails Board { get; internal set; } = board;

    public Task ReloadAsync() => IsGone ? Task.CompletedTask : reload();

    /// <summary>True once the user can no longer see the board: removed from it, or it was deleted.</summary>
    public bool IsGone { get; private set; }

    /// <summary>For what covers the board, such as a dialog, so that it closes when <see cref="IsGone"/>.</summary>
    public event Action? Gone;

    internal void MarkGone()
    {
        if (!IsGone)
        {
            IsGone = true;
            Gone?.Invoke();
        }
    }

    /// <summary>Why the last change failed, or null when it did not. <c>BoardPage</c> shows it.</summary>
    public string? Error { get; private set; }

    public void DismissError() => Error = null;

    /// <summary>
    /// Sends a change and then reloads the board, whether it worked or not. A change that is refused or does not
    /// arrive is reported with <paramref name="failure"/>, or with <paramref name="conflict"/> when the server
    /// answers 409. True when the change was stored. A part that covers the board, such as a dialog, passes
    /// <paramref name="show"/> to report the failure itself.
    /// </summary>
    public async Task<bool> ChangeAsync(
        Func<Task<HttpResponseMessage>> send, string failure, string? conflict = null, Action<string>? show = null)
    {
        Error = null;
        string? error = null;
        try
        {
            using var response = await send();
            if (!response.IsSuccessStatusCode)
            {
                error = response.StatusCode == HttpStatusCode.Conflict ? conflict ?? failure : failure;
            }
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            error = failure;
        }

        if (error is not null && show is not null)
        {
            show(error);
        }
        else
        {
            Error = error;
        }

        await ReloadAsync();
        return error is null;
    }

    /// <summary>For what only the owner is offered. The server checks for itself.</summary>
    public bool IsOwnedBy(ClaimsPrincipal user) =>
        user.FindFirst(ClaimTypes.NameIdentifier)?.Value == Board.OwnerId.ToString();

    public LabelDetails Label(Guid id) => Board.Labels.First(label => label.Id == id);

    /// <summary>Held here, so that it is gone with the open board: after a reload or after leaving.</summary>
    public CardFilter Filter { get; private set; } = CardFilter.None;

    public event Action? FilterChanged;

    public void FilterBy(CardFilter filter)
    {
        Filter = filter;
        FilterChanged?.Invoke();
    }

    /// <summary>The cards of the list that match the filter, from top to bottom.</summary>
    public CardSummary[] VisibleCards(ListDetails list) =>
        [.. list.Cards.Where(card => Filter.Matches(card.Title, card.Description, card.LabelIds))];
}
