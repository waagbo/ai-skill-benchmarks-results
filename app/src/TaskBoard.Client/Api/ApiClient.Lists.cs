using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Client.Api;

// Each call here also accepts NotFound: the Board or the List is gone, which reading the Board again shows.
public sealed partial class ApiClient
{
    /// <summary>False when the List was not added.</summary>
    public async Task<bool> AddListAsync(Guid boardId, string name) =>
        MadeUnlessOvertaken(await http.PostAsJsonAsync($"api/boards/{boardId}/lists", new AddListRequest(name)));

    /// <summary>False when the List was not renamed.</summary>
    public async Task<bool> RenameListAsync(Guid boardId, Guid listId, string name) =>
        MadeUnlessOvertaken(await http.PutAsJsonAsync(
            $"api/boards/{boardId}/lists/{listId}", new RenameListRequest(name)));

    public async Task MoveListAsync(Guid boardId, Guid listId, ListDirection direction) =>
        MadeUnlessOvertaken(await http.PostAsJsonAsync(
            $"api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(direction)));

    /// <summary>Also accepts Conflict: a Card has been put into the List meanwhile.</summary>
    public async Task RemoveListAsync(Guid boardId, Guid listId)
    {
        var response = await http.DeleteAsync($"api/boards/{boardId}/lists/{listId}");
        if (response.StatusCode != HttpStatusCode.Conflict)
            MadeUnlessOvertaken(response);
    }
}
