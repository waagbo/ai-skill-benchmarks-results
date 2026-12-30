using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Comments for tests.</summary>
public static class CommentTestData
{
    /// <summary>What the card dialog's comment button sends.</summary>
    public static Task<HttpResponseMessage> AddCommentAsync(
        this HttpClient browser, Guid boardId, Guid cardId, string text) =>
        browser.PostAsJsonAsync($"/api/boards/{boardId}/cards/{cardId}/comments", new AddCommentRequest(text));

    /// <summary>What confirming a Comment's delete control sends.</summary>
    public static Task<HttpResponseMessage> DeleteCommentAsync(
        this HttpClient browser, Guid boardId, Guid cardId, Guid commentId) =>
        browser.DeleteAsync($"/api/boards/{boardId}/cards/{cardId}/comments/{commentId}");

    /// <summary>The Card's Comments as the card dialog lists them.</summary>
    public static async Task<CommentDto[]> GetCommentsAsync(this HttpClient browser, Guid boardId, Guid cardId) =>
        (await browser.GetFromJsonAsync<CommentDto[]>($"/api/boards/{boardId}/cards/{cardId}/comments"))!;
}
