using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>False when it was not added.</summary>
    public async Task<bool> AddCardAsync(Guid boardId, Guid listId, string title) =>
        EnsureDoneOrGone(await http.PostAsJsonAsync(
            $"api/boards/{boardId}/lists/{listId}/cards", new AddCardRequest(title)));

    /// <summary>Null when the Card is no longer on the Board.</summary>
    public Task<CardDto?> GetCardAsync(Guid boardId, Guid cardId) =>
        GetOrNullAsync<CardDto>($"api/boards/{boardId}/cards/{cardId}");

    /// <summary>Null when saved, else why the server refused.</summary>
    public async Task<string?> SaveCardAsync(Guid boardId, Guid cardId, SaveCardRequest request) =>
        await CardRefusalOfAsync(await http.PutAsJsonAsync($"api/boards/{boardId}/cards/{cardId}", request));
}
