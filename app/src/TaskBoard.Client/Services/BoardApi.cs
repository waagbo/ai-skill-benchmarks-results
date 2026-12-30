using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <param name="Error">A sentence to show, or null when the request succeeded.</param>
/// <param name="IsConflict">Someone else changed the thing first; reloading is the way out.</param>
public sealed record ApiResult(string? Error, bool IsConflict = false)
{
    public static readonly ApiResult Success = new((string?)null);

    public bool Ok => Error is null;
}

public sealed class BoardApi(HttpClient http)
{
    public async Task<List<BoardSummary>> GetBoardsAsync() =>
        await http.GetFromJsonAsync<List<BoardSummary>>("api/boards") ?? [];

    /// <returns>Null when there is no such board for this user.</returns>
    public async Task<BoardDetail?> GetBoardAsync(Guid boardId)
    {
        using var response = await http.GetAsync($"api/boards/{boardId}");
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<BoardDetail>();
    }

    public Task<ApiResult> CreateBoardAsync(string name) =>
        SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task<ApiResult> DeleteBoardAsync(Guid boardId) => SendAsync(HttpMethod.Delete, $"api/boards/{boardId}");

    public Task<ApiResult> AddListAsync(Guid boardId, string name) =>
        SendAsync(HttpMethod.Post, $"api/boards/{boardId}/lists", new ListNameRequest(name));

    public Task<ApiResult> RenameListAsync(Guid listId, string name) =>
        SendAsync(HttpMethod.Put, $"api/lists/{listId}", new ListNameRequest(name));

    public Task<ApiResult> MoveListAsync(Guid listId, int offset) =>
        SendAsync(HttpMethod.Post, $"api/lists/{listId}/move", new MoveListRequest(offset));

    public Task<ApiResult> RemoveListAsync(Guid listId) => SendAsync(HttpMethod.Delete, $"api/lists/{listId}");

    public Task<ApiResult> AddCardAsync(Guid listId, string title) =>
        SendAsync(HttpMethod.Post, $"api/lists/{listId}/cards", new AddCardRequest(title));

    public Task<ApiResult> UpdateCardAsync(Guid cardId, UpdateCardRequest request) =>
        SendAsync(HttpMethod.Put, $"api/cards/{cardId}", request);

    public Task<ApiResult> MoveCardAsync(Guid cardId, MoveCardRequest request) =>
        SendAsync(HttpMethod.Post, $"api/cards/{cardId}/move", request);

    public Task<ApiResult> AddMemberAsync(Guid boardId, string email) =>
        SendAsync(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task<ApiResult> RemoveMemberAsync(Guid boardId, Guid userId) =>
        SendAsync(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public async Task<List<ArchivedCardDto>> GetArchivedCardsAsync(Guid boardId) =>
        await http.GetFromJsonAsync<List<ArchivedCardDto>>($"api/boards/{boardId}/archived-cards") ?? [];

    public Task<ApiResult> ArchiveCardAsync(Guid cardId, int version) =>
        SendAsync(HttpMethod.Post, $"api/cards/{cardId}/archive", new CardVersionRequest(version));

    /// <returns>Where the card went, when it was restored.</returns>
    public async Task<(ApiResult Result, RestoreOutcome? Outcome)> RestoreCardAsync(Guid cardId, int version)
    {
        RestoreOutcome? outcome = null;
        var result = await SendAsync(
            HttpMethod.Post, $"api/cards/{cardId}/restore", new CardVersionRequest(version),
            async response => outcome = await response.Content.ReadFromJsonAsync<RestoreOutcome>());
        return (result, outcome);
    }

    /// <returns>The new label when it was created.</returns>
    public async Task<(ApiResult Result, LabelDto? Label)> AddLabelAsync(
        Guid boardId, string name, LabelColor color)
    {
        LabelDto? label = null;
        var result = await SendAsync(
            HttpMethod.Post, $"api/boards/{boardId}/labels", new AddLabelRequest(name, color),
            async response => label = await response.Content.ReadFromJsonAsync<LabelDto>());
        return (result, label);
    }

    public Task<ApiResult> RenameLabelAsync(Guid labelId, string name) =>
        SendAsync(HttpMethod.Put, $"api/labels/{labelId}", new RenameLabelRequest(name));

    private async Task<ApiResult> SendAsync(
        HttpMethod method, string url, object? body = null, Func<HttpResponseMessage, Task>? onSuccess = null)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType());
            }

            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                if (onSuccess is not null)
                {
                    await onSuccess(response);
                }

                return ApiResult.Success;
            }

            var detail = response.StatusCode == HttpStatusCode.NotFound
                ? "This no longer exists. Reload to see the board as it is now."
                : await ReadDetailAsync(response);
            return new ApiResult(
                detail ?? "That did not work. Reload and try again.",
                response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.NotFound);
        }
        catch (HttpRequestException)
        {
            return new ApiResult("The server could not be reached. Try again.");
        }
    }

    private static async Task<string?> ReadDetailAsync(HttpResponseMessage response)
    {
        try
        {
            return (await response.Content.ReadFromJsonAsync<ProblemBody>())?.Detail;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ProblemBody(string? Detail);
}
