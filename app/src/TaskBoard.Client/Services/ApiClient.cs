using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public record ApiResult(HttpStatusCode Status, string? Error)
{
    public bool Ok => Error is null;
}

public sealed record ApiResult<T>(HttpStatusCode Status, string? Error, T? Value) : ApiResult(Status, Error);

/// <summary>Every call to the server. A failed call returns a message that can be shown as it is.</summary>
public sealed class ApiClient(HttpClient http, SessionState session)
{
    public Task<ApiResult<UserDto>> LoginAsync(string email, string password) =>
        SendAsync<UserDto>(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));

    public Task<ApiResult> LogoutAsync() => SendAsync(HttpMethod.Post, "api/auth/logout");

    public Task<ApiResult<List<BoardSummaryDto>>> GetBoardsAsync() =>
        SendAsync<List<BoardSummaryDto>>(HttpMethod.Get, "api/boards");

    public Task<ApiResult<BoardSummaryDto>> CreateBoardAsync(string name) =>
        SendAsync<BoardSummaryDto>(HttpMethod.Post, "api/boards", new NameRequest(name));

    public Task<ApiResult<BoardDto>> GetBoardAsync(Guid boardId) =>
        SendAsync<BoardDto>(HttpMethod.Get, $"api/boards/{boardId}");

    public Task<ApiResult> DeleteBoardAsync(Guid boardId) => SendAsync(HttpMethod.Delete, $"api/boards/{boardId}");

    public Task<ApiResult<MemberDto>> AddMemberAsync(Guid boardId, string email) =>
        SendAsync<MemberDto>(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task<ApiResult> RemoveMemberAsync(Guid boardId, Guid userId) =>
        SendAsync(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public Task<ApiResult<ListDto>> AddListAsync(Guid boardId, string name) =>
        SendAsync<ListDto>(HttpMethod.Post, $"api/boards/{boardId}/lists", new NameRequest(name));

    public Task<ApiResult> RenameListAsync(Guid boardId, Guid listId, string name) =>
        SendAsync(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}", new NameRequest(name));

    public Task<ApiResult> MoveListAsync(Guid boardId, Guid listId, int index) =>
        SendAsync(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}/position", new MoveListRequest(index));

    public Task<ApiResult<CardDto>> AddCardAsync(Guid boardId, Guid listId, string title) =>
        SendAsync<CardDto>(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<ApiResult<CardDetailsDto>> GetCardAsync(Guid boardId, Guid cardId) =>
        SendAsync<CardDetailsDto>(HttpMethod.Get, $"api/boards/{boardId}/cards/{cardId}");

    public Task<ApiResult> UpdateCardAsync(Guid boardId, Guid cardId, UpdateCardRequest card) =>
        SendAsync(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}", card);

    public Task<ApiResult> MoveCardAsync(Guid boardId, Guid cardId, Guid listId, Guid? beforeCardId) =>
        SendAsync(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}/position", new MoveCardRequest(listId, beforeCardId));

    public Task<ApiResult> RemoveCardAsync(Guid boardId, Guid cardId) =>
        SendAsync(HttpMethod.Delete, $"api/boards/{boardId}/cards/{cardId}");

    public Task<ApiResult<LabelDto>> AddLabelAsync(Guid boardId, string name, LabelColour colour) =>
        SendAsync<LabelDto>(HttpMethod.Post, $"api/boards/{boardId}/labels", new CreateLabelRequest(name, colour));

    public Task<ApiResult> RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        SendAsync(HttpMethod.Put, $"api/boards/{boardId}/labels/{labelId}", new NameRequest(name));

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, object? body = null) =>
        await SendAsync<object>(method, url, body, readValue: false);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body = null, bool readValue = true)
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
                var value = readValue ? await response.Content.ReadFromJsonAsync<T>() : default;
                return new(response.StatusCode, null, value);
            }

            // The session ran out. The router then shows the sign-in page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && url != "api/auth/login")
            {
                session.SignedOut();
            }

            return new(response.StatusCode, await ReadErrorAsync(response), default);
        }
        catch (HttpRequestException)
        {
            return new(default, "The server cannot be reached. Try again.", default);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("errors", out var errors) && errors.EnumerateObject().Any())
            {
                return errors.EnumerateObject().First().Value[0].GetString()!;
            }

            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
            {
                return text;
            }
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Sign in again.",
            HttpStatusCode.NotFound => "This no longer exists, or you do not have access to it.",
            HttpStatusCode.TooManyRequests => "Too many attempts. Wait a minute and try again.",
            _ => "Something went wrong. Try again.",
        };
    }
}
