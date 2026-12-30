using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null once the User is added. Otherwise why not, in words to show the Owner.</summary>
    public async Task<string?> AddMemberAsync(Guid boardId, string email, BoardRole role) =>
        await RefusalOfAsync(
            await http.PostAsJsonAsync($"api/boards/{boardId}/members", new AddMemberRequest(email, role)),
            HttpStatusCode.UnprocessableEntity, HttpStatusCode.Conflict);

    public async Task ChangeRoleAsync(Guid boardId, Guid userId, BoardRole role) =>
        MadeUnlessOvertaken(await http.PutAsJsonAsync(
            $"api/boards/{boardId}/members/{userId}", new ChangeRoleRequest(role)));

    public async Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        MadeUnlessOvertaken(await http.DeleteAsync($"api/boards/{boardId}/members/{userId}"));
}
