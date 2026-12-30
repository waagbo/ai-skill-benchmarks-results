using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>
/// The open board. Changes are sent one at a time, and each answer is the board as the server
/// now has it.
/// </summary>
public sealed class BoardStore(ApiClient api, Guid boardId)
{
    private readonly SemaphoreSlim _queue = new(1, 1);
    private int _pending;

    public Guid BoardId => boardId;

    public BoardDto? Board { get; private set; }

    public event Action? Changed;

    private string Url => $"api/boards/{boardId}";

    public Task ReloadAsync() => RunAsync(() => api.GetAsync<BoardDto>(Url));

    public Task AddListAsync(string name) => PostAsync("lists", new CreateListRequest(name));

    public Task RenameListAsync(Guid listId, string name) =>
        ChangeAsync(HttpMethod.Put, $"lists/{listId}", new RenameListRequest(name));

    public Task MoveListAsync(Guid listId, int position) =>
        PostAsync($"lists/{listId}/move", new MoveListRequest(position));

    public Task AddCardAsync(Guid listId, string title) =>
        PostAsync($"lists/{listId}/cards", new CreateCardRequest(title));

    public Task UpdateCardAsync(Guid cardId, UpdateCardRequest request) =>
        ChangeAsync(HttpMethod.Put, $"cards/{cardId}", request);

    public Task RemoveCardAsync(Guid cardId) => ChangeAsync(HttpMethod.Delete, $"cards/{cardId}");

    /// <summary>Shows the card in its new place at once, then tells the server.</summary>
    public Task MoveCardAsync(Guid cardId, Guid toListId, Guid? beforeCardId)
    {
        var from = Board?.Lists.FirstOrDefault(l => l.Cards.Any(c => c.Id == cardId));
        var to = Board?.Lists.FirstOrDefault(l => l.Id == toListId);
        if (from is not null && to is not null && beforeCardId != cardId)
        {
            var card = from.Cards.First(c => c.Id == cardId);
            from.Cards.Remove(card);
            var index = to.Cards.FindIndex(c => c.Id == beforeCardId);
            to.Cards.Insert(index < 0 ? to.Cards.Count : index, card);
            Changed?.Invoke();
        }

        return PostAsync($"cards/{cardId}/move", new MoveCardRequest(toListId, beforeCardId));
    }

    public Task AddLabelAsync(string name, LabelColor color) =>
        PostAsync("labels", new CreateLabelRequest(name, color));

    public Task RenameLabelAsync(Guid labelId, string name) =>
        ChangeAsync(HttpMethod.Put, $"labels/{labelId}", new RenameLabelRequest(name));

    public Task AddMemberAsync(string email) => PostAsync("members", new AddMemberRequest(email));

    public Task RemoveMemberAsync(Guid userId) => ChangeAsync(HttpMethod.Delete, $"members/{userId}");

    private Task PostAsync(string path, object body) => ChangeAsync(HttpMethod.Post, path, body);

    private Task ChangeAsync(HttpMethod method, string path, object? body = null) =>
        RunAsync(() => api.SendAsync<BoardDto>(method, $"{Url}/{path}", body));

    private async Task RunAsync(Func<Task<BoardDto>> call)
    {
        _pending++;
        await _queue.WaitAsync();
        try
        {
            var board = await call();

            // With more changes waiting, this answer is already out of date.
            if (_pending == 1)
            {
                Board = board;
                Changed?.Invoke();
            }
        }
        catch (ApiException) when (_pending == 1 && Board is not null)
        {
            await RestoreAsync();
            throw;
        }
        finally
        {
            _pending--;
            _queue.Release();
        }
    }

    /// <summary>After a failed change, shows what the server really has.</summary>
    private async Task RestoreAsync()
    {
        try
        {
            Board = await api.GetAsync<BoardDto>(Url);
            Changed?.Invoke();
        }
        catch (ApiException)
        {
            // The first failure is the one to report.
        }
    }
}
