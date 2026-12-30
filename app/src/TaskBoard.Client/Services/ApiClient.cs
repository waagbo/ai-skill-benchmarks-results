using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>A request the server refused or that never reached it. The message is meant for the user.</summary>
public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http, Session session)
{
    public async Task SignInAsync(string email, string password)
    {
        var response = await SendAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password), expireOnUnauthorized: false);
        session.Set(await response.Content.ReadFromJsonAsync<UserDto>());
    }

    public async Task SignOutAsync()
    {
        await SendAsync(HttpMethod.Post, "api/auth/logout");
        session.Set(null);
    }

    public Task<List<BoardSummaryDto>> GetBoardsAsync() => GetAsync<List<BoardSummaryDto>>("api/boards");

    public Task<BoardDto> GetBoardAsync(Guid boardId) => GetAsync<BoardDto>($"api/boards/{boardId}");

    public Task CreateBoardAsync(string name) =>
        SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task CreateListAsync(Guid boardId, string name) =>
        SendAsync(HttpMethod.Post, $"api/boards/{boardId}/lists", new CreateListRequest(name));

    public Task RenameListAsync(Guid listId, string name) =>
        SendAsync(HttpMethod.Put, $"api/lists/{listId}", new RenameListRequest(name));

    public Task MoveListAsync(Guid listId, int index) =>
        SendAsync(HttpMethod.Post, $"api/lists/{listId}/move", new MoveListRequest(index));

    public Task CreateCardAsync(Guid listId, string title) =>
        SendAsync(HttpMethod.Post, $"api/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<CardDto> GetCardAsync(Guid cardId) => GetAsync<CardDto>($"api/cards/{cardId}");

    public Task UpdateCardAsync(Guid cardId, UpdateCardRequest request) =>
        SendAsync(HttpMethod.Put, $"api/cards/{cardId}", request);

    public Task DeleteCardAsync(Guid cardId) => SendAsync(HttpMethod.Delete, $"api/cards/{cardId}");

    public Task MoveCardAsync(Guid cardId, Guid listId, Guid? beforeCardId) =>
        SendAsync(HttpMethod.Post, $"api/cards/{cardId}/move", new MoveCardRequest(listId, beforeCardId));

    public Task AddMemberAsync(Guid boardId, string email) =>
        SendAsync(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        SendAsync(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public async Task<LabelDto> CreateLabelAsync(Guid boardId, string name, LabelColor color)
    {
        var response = await SendAsync(HttpMethod.Post, $"api/boards/{boardId}/labels", new CreateLabelRequest(name, color));
        return (await response.Content.ReadFromJsonAsync<LabelDto>())!;
    }

    private async Task<T> GetAsync<T>(string url)
    {
        var response = await SendAsync(HttpMethod.Get, url);
        try
        {
            return (await response.Content.ReadFromJsonAsync<T>())!;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or JsonException)
        {
            throw Unreachable();
        }
    }

    private static ApiException Unreachable() => new(null, "The server could not be reached. Try again.");

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, bool expireOnUnauthorized = true)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
        };

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException)
        {
            // A cancellation here is HttpClient giving up after its timeout.
            throw Unreachable();
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && expireOnUnauthorized)
        {
            // The session has ended; this takes the user to the sign-in page.
            session.Set(null);
        }

        throw new ApiException(response.StatusCode, await ReadMessageAsync(response));
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (problem.RootElement.TryGetProperty("errors", out var errors))
            {
                return string.Join(" ", errors.EnumerateObject()
                    .SelectMany(field => field.Value.EnumerateArray())
                    .Select(message => message.GetString()));
            }

            if (problem.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { } text)
            {
                return text;
            }
        }
        catch (JsonException)
        {
            // Not a problem document; fall through to the message for the status code.
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has ended. Sign in again.",
            HttpStatusCode.Forbidden => "Only the owner of the board can do that.",
            HttpStatusCode.NotFound => "That no longer exists, or you no longer have access to it.",
            HttpStatusCode.TooManyRequests => "Too many failed attempts. Wait a few minutes and try again.",
            _ => "Something went wrong. Try again.",
        };
    }
}
