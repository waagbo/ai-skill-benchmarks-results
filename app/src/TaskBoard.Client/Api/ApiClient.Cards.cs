using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>False when the Card was not added.</summary>
    public async Task<bool> AddCardAsync(Guid boardId, Guid listId, string title) =>
        MadeUnlessOvertaken(await http.PostAsJsonAsync(
            $"api/boards/{boardId}/lists/{listId}/cards", new AddCardRequest(title)));

    /// <summary>Null when the Card is no longer on the Board.</summary>
    public async Task<CardDto?> GetCardAsync(Guid boardId, Guid cardId)
    {
        var response = await http.GetAsync($"api/boards/{boardId}/cards/{cardId}");
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CardDto>();
    }

    /// <summary>Null when saved, else why the server refused.</summary>
    public async Task<string?> SaveCardAsync(Guid boardId, Guid cardId, SaveCardRequest request) =>
        await CardRefusalOfAsync(await http.PutAsJsonAsync($"api/boards/{boardId}/cards/{cardId}", request));
}
