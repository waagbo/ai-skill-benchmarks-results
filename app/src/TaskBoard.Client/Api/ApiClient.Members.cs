using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null once the User is added. Otherwise why not, in words to show the Owner.</summary>
    public async Task<string?> AddMemberAsync(Guid boardId, string email) =>
        await RefusalOfAsync(
            await http.PostAsJsonAsync($"api/boards/{boardId}/members", new AddMemberRequest(email)),
            HttpStatusCode.UnprocessableEntity, HttpStatusCode.Conflict);

    public async Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        EnsureDoneOrGone(await http.DeleteAsync($"api/boards/{boardId}/members/{userId}"));
}
