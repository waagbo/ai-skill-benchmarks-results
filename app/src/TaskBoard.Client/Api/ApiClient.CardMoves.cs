using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Null when moved, else why the server refused.</summary>
    public async Task<string?> MoveCardAsync(Guid boardId, Guid cardId, MoveCardRequest request) =>
        await CardRefusalOfAsync(await http.PostAsJsonAsync($"api/boards/{boardId}/cards/{cardId}/move", request));
}
