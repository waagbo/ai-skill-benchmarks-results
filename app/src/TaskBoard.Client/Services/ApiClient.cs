using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>A request the server refused. The message is meant to be shown to the user.</summary>
public sealed class ApiException(string message, HttpStatusCode? status = null) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http, Session session)
{
    public async Task SignInAsync(string email, string password)
    {
        using var response = await SendAsync(
            HttpMethod.Post, "api/auth/login", new LoginRequest(email, password), signOutOnUnauthorized: false);
        session.SignedIn(await ReadAsync<UserDto>(response));
    }

    public async Task SignOutAsync()
    {
        await CommandAsync(HttpMethod.Post, "api/auth/logout");
        session.SignedOut();
    }

    public Task<List<BoardSummaryDto>> GetBoardsAsync() => GetAsync<List<BoardSummaryDto>>("api/boards");

    public Task<Guid> CreateBoardAsync(string name) => CreateAsync("api/boards", new CreateBoardRequest(name));

    public Task<BoardDto> GetBoardAsync(Guid boardId) => GetAsync<BoardDto>($"api/boards/{boardId}");

    public Task DeleteBoardAsync(Guid boardId) => CommandAsync(HttpMethod.Delete, $"api/boards/{boardId}");

    public Task AddMemberAsync(Guid boardId, string email) =>
        CommandAsync(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        CommandAsync(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public Task<Guid> CreateListAsync(Guid boardId, string name) =>
        CreateAsync($"api/boards/{boardId}/lists", new CreateListRequest(name));

    public Task RenameListAsync(Guid boardId, Guid listId, string name) =>
        CommandAsync(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}", new RenameListRequest(name));

    public Task MoveListAsync(Guid boardId, Guid listId, int position) =>
        CommandAsync(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(position));

    public Task<Guid> CreateCardAsync(Guid boardId, Guid listId, string title) =>
        CreateAsync($"api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<CardDto> GetCardAsync(Guid boardId, Guid cardId) =>
        GetAsync<CardDto>($"api/boards/{boardId}/cards/{cardId}");

    public Task UpdateCardAsync(Guid boardId, Guid cardId, UpdateCardRequest request) =>
        CommandAsync(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}", request);

    public Task MoveCardAsync(Guid boardId, Guid cardId, Guid listId, Guid? beforeCardId) =>
        CommandAsync(
            HttpMethod.Post,
            $"api/boards/{boardId}/cards/{cardId}/move",
            new MoveCardRequest(listId, beforeCardId));

    public Task DeleteCardAsync(Guid boardId, Guid cardId) =>
        CommandAsync(HttpMethod.Delete, $"api/boards/{boardId}/cards/{cardId}");

    public Task<Guid> CreateLabelAsync(Guid boardId, string name, LabelColor color) =>
        CreateAsync($"api/boards/{boardId}/labels", new CreateLabelRequest(name, color));

    public Task RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        CommandAsync(HttpMethod.Put, $"api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name));

    private async Task<T> GetAsync<T>(string uri)
    {
        using var response = await SendAsync(HttpMethod.Get, uri);
        return await ReadAsync<T>(response);
    }

    private async Task<Guid> CreateAsync<TRequest>(string uri, TRequest body)
    {
        using var response = await SendAsync(HttpMethod.Post, uri, body);
        return (await ReadAsync<CreatedDto>(response)).Id;
    }

    private async Task CommandAsync(HttpMethod method, string uri, object? body = null)
    {
        using var response = await SendAsync(method, uri, body);
    }

    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method, string uri, object? body = null, bool signOutOnUnauthorized = true)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException("The server could not be reached. Check your connection and try again.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            // The session ran out. Changing the state sends the user to the sign-in page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && signOutOnUnauthorized)
            {
                session.SignedOut();
            }

            throw new ApiException(await ErrorMessageAsync(response), response.StatusCode);
        }
    }

    private static async Task<string> ErrorMessageAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            && await response.Content.ReadFromJsonAsync<Problem>() is { Detail: { Length: > 0 } detail })
        {
            return detail;
        }

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has ended. Sign in again.",
            HttpStatusCode.NotFound => "That no longer exists, or you no longer have access to it.",
            _ => "Something went wrong. Please try again.",
        };
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>()
        ?? throw new ApiException("The server sent an empty answer.");

    private sealed record Problem(string? Detail);
}
