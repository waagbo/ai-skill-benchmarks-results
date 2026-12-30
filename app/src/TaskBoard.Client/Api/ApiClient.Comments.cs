using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Api;

public sealed partial class ApiClient
{
    /// <summary>Oldest first. Null when the Card is no longer on the Board.</summary>
    public async Task<IReadOnlyList<CommentDto>?> GetCommentsAsync(Guid boardId, Guid cardId) =>
        await GetOrNullAsync<CommentDto[]>(CommentsPath(boardId, cardId));

    /// <summary>Null when stored, else why not.</summary>
    public async Task<string?> AddCommentAsync(Guid boardId, Guid cardId, string text) =>
        await CardRefusalOfAsync(
            await http.PostAsJsonAsync(CommentsPath(boardId, cardId), new AddCommentRequest(text)));

    /// <summary>Null when it is deleted, by this request or before, else why not.</summary>
    public async Task<string?> DeleteCommentAsync(Guid boardId, Guid cardId, Guid commentId) =>
        await CardRefusalOfAsync(await http.DeleteAsync($"{CommentsPath(boardId, cardId)}/{commentId}"));

    private static string CommentsPath(Guid boardId, Guid cardId) => $"api/boards/{boardId}/cards/{cardId}/comments";
}
