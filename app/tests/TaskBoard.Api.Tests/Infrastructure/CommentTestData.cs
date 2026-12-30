using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Comments for tests.</summary>
public static class CommentTestData
{
    public static string CommentsPath(Guid boardId, Guid cardId) => $"/api/boards/{boardId}/cards/{cardId}/comments";

    /// <summary>What the submit button for a new Comment sends.</summary>
    public static Task<HttpResponseMessage> PostCommentAsync(
        this HttpClient browser, Guid boardId, Guid cardId, string text) =>
        browser.PostAsJsonAsync(CommentsPath(boardId, cardId), new AddCommentRequest(text));

    /// <summary>A new Comment on the Card, by the User signed in on this browser.</summary>
    public static async Task<CommentDto> AddCommentAsync(
        this HttpClient browser, Guid boardId, Guid cardId, string text = "Test comment")
    {
        var response = await browser.PostCommentAsync(boardId, cardId, text);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CommentDto>())!;
    }

    /// <summary>What the delete button of a Comment sends, once confirmed.</summary>
    public static Task<HttpResponseMessage> DeleteCommentAsync(
        this HttpClient browser, Guid boardId, Guid cardId, Guid commentId) =>
        browser.DeleteAsync($"{CommentsPath(boardId, cardId)}/{commentId}");

    /// <summary>The Card's Comments as the card dialog reads them.</summary>
    public static async Task<IReadOnlyList<CommentDto>> GetCommentsAsync(
        this HttpClient browser, Guid boardId, Guid cardId) =>
        (await browser.GetFromJsonAsync<CommentDto[]>(CommentsPath(boardId, cardId)))!;
}
