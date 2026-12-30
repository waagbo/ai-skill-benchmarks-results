using System.Net.Http.Json;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Members;

public sealed class MembersApi(HttpClient http) : IApiClient
{
    public Task AddAsync(Guid boardId, string email) =>
        http.PostAsJsonAsync($"api/boards/{boardId}/members", new AddMemberRequest(email)).EnsureSucceededAsync();

    public Task RemoveAsync(Guid boardId, Guid userId) =>
        http.DeleteAsync($"api/boards/{boardId}/members/{userId}").EnsureSucceededAsync();
}
