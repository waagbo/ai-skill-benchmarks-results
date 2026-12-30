using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null when added, else why the server refused.</summary>
    public async Task<string?> AddLabelAsync(Guid boardId, string name, LabelColor color) =>
        await RefusalOfAsync(
            await http.PostAsJsonAsync($"api/boards/{boardId}/labels", new AddLabelRequest(name, color)),
            HttpStatusCode.Conflict);

    /// <summary>Null when renamed, else why the server refused.</summary>
    public async Task<string?> RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        await RefusalOfAsync(
            await http.PutAsJsonAsync($"api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name)),
            HttpStatusCode.Conflict);
}
