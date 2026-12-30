using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>
/// The open board. Changes are sent one at a time, in the order the user made them, and every answer
/// is the whole board, so the screen also picks up what other members did in the meantime.
/// </summary>
public sealed class BoardStore(ApiClient api, Guid boardId)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private int _queued;

    public BoardDto? Board { get; private set; }

    public event Action? Changed;

    public Task<string?> LoadAsync() => SendAsync(HttpMethod.Get, "");

    public Task<string?> CreateListAsync(string name) =>
        SendAsync(HttpMethod.Post, "/lists", new CreateListRequest(name));

    public Task<string?> RenameListAsync(Guid listId, string name) =>
        SendAsync(HttpMethod.Put, $"/lists/{listId}", new RenameListRequest(name));

    public Task<string?> MoveListAsync(Guid listId, int offset) =>
        SendAsync(HttpMethod.Post, $"/lists/{listId}/move", new MoveListRequest(offset));

    public Task<string?> CreateCardAsync(Guid listId, string title) =>
        SendAsync(HttpMethod.Post, $"/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<string?> UpdateCardAsync(Guid cardId, UpdateCardRequest request) =>
        SendAsync(HttpMethod.Put, $"/cards/{cardId}", request);

    public Task<string?> RemoveCardAsync(Guid cardId) => SendAsync(HttpMethod.Delete, $"/cards/{cardId}");

    public Task<string?> CreateLabelAsync(string name, string color) =>
        SendAsync(HttpMethod.Post, "/labels", new CreateLabelRequest(name, color));

    public Task<string?> AddMemberAsync(string email) =>
        SendAsync(HttpMethod.Post, "/members", new AddMemberRequest(email));

    public Task<string?> RemoveMemberAsync(Guid userId) => SendAsync(HttpMethod.Delete, $"/members/{userId}");

    /// <summary>Shows the move at once and then saves it.</summary>
    public Task<string?> MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId)
    {
        ApplyMove(cardId, listId, beforeCardId);
        return SendAsync(HttpMethod.Post, $"/cards/{cardId}/move", new MoveCardRequest(listId, beforeCardId));
    }

    private void ApplyMove(Guid cardId, Guid listId, Guid? beforeCardId)
    {
        var card = Board?.Lists.SelectMany(l => l.Cards).FirstOrDefault(c => c.Id == cardId);
        if (Board is null || card is null)
        {
            return;
        }

        var lists = Board.Lists.Select(list =>
        {
            var cards = list.Cards.Where(c => c.Id != cardId).ToList();
            if (list.Id == listId)
            {
                var index = beforeCardId is { } before ? cards.FindIndex(c => c.Id == before) : -1;
                cards.Insert(index < 0 ? cards.Count : index, card);
            }

            return list with { Cards = cards };
        });

        Board = Board with { Lists = [.. lists] };
        Changed?.Invoke();
    }

    /// <returns><c>null</c> on success, otherwise a message for the user.</returns>
    private async Task<string?> SendAsync(HttpMethod method, string path, object? body = null)
    {
        _queued++;
        await _gate.WaitAsync();
        try
        {
            var board = await api.SendAsync<BoardDto>(method, $"api/boards/{boardId}{path}", body);

            // An answer that predates a change still waiting to be sent would undo it on screen.
            if (_queued == 1)
            {
                Board = board;
            }

            return null;
        }
        catch (ApiException exception)
        {
            // Show what the server really has, for instance after a move that could not be saved.
            try
            {
                Board = await api.GetAsync<BoardDto>($"api/boards/{boardId}");
            }
            catch (ApiException reload)
            {
                if (reload.Status == System.Net.HttpStatusCode.NotFound)
                {
                    Board = null;
                }
            }

            return exception.Message;
        }
        finally
        {
            _queued--;
            _gate.Release();
            Changed?.Invoke();
        }
    }
}
