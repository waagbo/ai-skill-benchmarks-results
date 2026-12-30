using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Client.Features.Lists;

public sealed class ListsApi(HttpClient http) : IApiClient
{
    public Task AddAsync(Guid boardId, string name) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/lists", new AddListRequest(name)).EnsureSucceededAsync();

    public Task RenameAsync(Guid boardId, Guid listId, string name) =>
        http.PutAsJsonAsync($"api/boards/{boardId}/lists/{listId}", new RenameListRequest(name)).EnsureSucceededAsync();

    public Task MoveAsync(Guid boardId, Guid listId, ListDirection direction) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(direction))
            .EnsureSucceededAsync();

    public Task RemoveAsync(Guid boardId, Guid listId) =>
        http.DeleteAsync($"api/boards/{boardId}/lists/{listId}").EnsureSucceededAsync();
}
