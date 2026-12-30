using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Archive;

public sealed class ArchiveApi(HttpClient http) : IApiClient
{
    public Task ArchiveAsync(Guid boardId, Guid cardId) =>
        http.PostAsync($"api/boards/{boardId}/cards/{cardId}/archive", null).EnsureSucceededAsync();

    public Task<List<ArchivedCard>> ListAsync(Guid boardId) =>
        http.GetAsync($"api/boards/{boardId}/cards/archived").ReadAsync<List<ArchivedCard>>();

    public Task RestoreAsync(Guid boardId, Guid cardId, Guid? listId) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/cards/{cardId}/restore", new RestoreCardRequest(listId))
            .EnsureSucceededAsync();
}
