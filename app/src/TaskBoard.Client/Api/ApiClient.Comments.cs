using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Oldest first. Null when the Card is no longer on the Board.</summary>
    public async Task<IReadOnlyList<CommentDto>?> GetCommentsAsync(Guid boardId, Guid cardId)
    {
        var response = await http.GetAsync($"api/boards/{boardId}/cards/{cardId}/comments");
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<CommentDto[]>();
    }

    /// <summary>Null when added, else why the server refused.</summary>
    public async Task<string?> AddCommentAsync(Guid boardId, Guid cardId, string text) =>
        await CardRefusalOfAsync(await http.PostAsJsonAsync(
            $"api/boards/{boardId}/cards/{cardId}/comments", new AddCommentRequest(text)));

    /// <summary>
    /// Nothing is reported when the Comment is gone already or may no longer be deleted: reading again shows it.
    /// </summary>
    public async Task DeleteCommentAsync(Guid boardId, Guid cardId, Guid commentId) =>
        MadeUnlessOvertaken(await http.DeleteAsync($"api/boards/{boardId}/cards/{cardId}/comments/{commentId}"));
}
