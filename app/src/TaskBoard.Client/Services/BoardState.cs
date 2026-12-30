using System.Net;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>The open board. Changes go to the server, and the board is then read again.</summary>
public class BoardState(BoardApi api)
{
    public BoardDto? Board { get; private set; }

    /// <summary>The board does not exist, or the user may not see it.</summary>
    public bool Missing { get; private set; }

    /// <summary>Why the last change was refused, until the user reloads or dismisses it.</summary>
    public string? Notice { get; private set; }

    public event Action? Changed;

    private string? _focusId;

    /// <returns>True once, for the control that was asked for.</returns>
    public bool TakeFocus(string elementId)
    {
        if (_focusId != elementId)
            return false;

        _focusId = null;
        return true;
    }

    public async Task OpenAsync(Guid boardId)
    {
        (Board, Missing, Notice) = (null, false, null);
        await LoadAsync(boardId);
    }

    public async Task ReloadAsync()
    {
        Notice = null;
        if (Board is not null)
            await LoadAsync(Board.Id);
    }

    /// <summary>Sends a change. A refused one is explained and leaves the screen as it was.</summary>
    /// <param name="focusId">The control that gets the focus once the board has been drawn again.</param>
    public async Task<bool> ApplyAsync(Task<ApiResult> request, string? focusId = null)
    {
        var result = await request;
        if (result.Ok)
        {
            Notice = null;
            if (Board is not null)
                await LoadAsync(Board.Id, focusId);
            return true;
        }

        Notice = Describe(result);
        Changed?.Invoke();
        return false;
    }

    /// <param name="index">The position among all cards of the target list, hidden ones included.</param>
    public Task<bool> MoveCardAsync(CardDto card, Guid listId, int index, string? focusId = null) =>
        ApplyAsync(api.PostAsync($"api/cards/{card.Id}/move", new MoveCardRequest(listId, index, card.Version)), focusId);

    public static string Describe(ApiResult result) => result.Status == HttpStatusCode.NotFound
        ? "That is no longer there. Someone else may have removed it."
        : result.Error!;

    public void Dismiss()
    {
        Notice = null;
        Changed?.Invoke();
    }

    private async Task LoadAsync(Guid boardId, string? focusId = null)
    {
        var (board, error) = await api.TryGetAsync<BoardDto>($"api/boards/{boardId}");
        if (error is not null)
        {
            // Keep what is on the screen and say what happened.
            Notice = error;
            Changed?.Invoke();
            return;
        }

        Board = board;
        // Set only now, so that the control being replaced cannot take the request.
        _focusId = focusId;
        Missing = Board is null;
        Changed?.Invoke();
    }
}
