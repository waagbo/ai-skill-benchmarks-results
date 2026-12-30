using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>List requests as the client application sends them.</summary>
public static class ListClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostListAsync(this HttpClient client, Guid boardId, string? name) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists", new { name }, Ct);

    /// <summary>Adds a List, for a test to work on.</summary>
    public static async Task<ListView> AddListAsync(this HttpClient client, Guid boardId, string name)
    {
        var response = await client.PostListAsync(boardId, name);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListView>(Ct))!;
    }

    public static Task<HttpResponseMessage> RenameListAsync(this HttpClient client, Guid boardId, Guid listId, string? name) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/lists/{listId}", new { name }, Ct);

    public static Task<HttpResponseMessage> MoveListAsync(this HttpClient client, Guid boardId, Guid listId, ListDirection direction) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/lists/{listId}/move", new { direction }, Ct);

    public static Task<HttpResponseMessage> DeleteListAsync(this HttpClient client, Guid boardId, Guid listId) =>
        client.DeleteAsync($"/api/boards/{boardId}/lists/{listId}", Ct);

    /// <summary>The names of the Board's Lists, left to right, as the Board page gets them.</summary>
    public static async Task<IEnumerable<string>> ListNamesAsync(this HttpClient client, Guid boardId) =>
        (await client.GetBoardAsync(boardId)).Lists.Select(list => list.Name);
}
