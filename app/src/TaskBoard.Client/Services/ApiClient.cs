using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>An API call failed. The message is meant for the user.</summary>
public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    public Task<UserDto> LoginAsync(string email, string password) =>
        SendAsync<UserDto>(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password), signInOn401: false);

    public Task LogoutAsync() => SendAsync(HttpMethod.Post, "api/auth/logout");

    public async Task<UserDto?> GetCurrentUserAsync()
    {
        try
        {
            return await SendAsync<UserDto>(HttpMethod.Get, "api/auth/me", signInOn401: false);
        }
        catch (ApiException e) when (e.Status == HttpStatusCode.Unauthorized)
        {
            return null;
        }
    }

    public Task<List<BoardSummary>> GetBoardsAsync() => SendAsync<List<BoardSummary>>(HttpMethod.Get, "api/boards");

    public Task CreateBoardAsync(string name) => SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task<BoardDto> GetBoardAsync(Guid boardId) => SendAsync<BoardDto>(HttpMethod.Get, Board(boardId));

    public Task DeleteBoardAsync(Guid boardId) => SendAsync(HttpMethod.Delete, Board(boardId));

    public Task AddMemberAsync(Guid boardId, string email) =>
        SendAsync(HttpMethod.Post, $"{Board(boardId)}/members", new AddMemberRequest(email));

    public Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        SendAsync(HttpMethod.Delete, $"{Board(boardId)}/members/{userId}");

    public Task<LabelDto> CreateLabelAsync(Guid boardId, string name, LabelColor color) =>
        SendAsync<LabelDto>(HttpMethod.Post, $"{Board(boardId)}/labels", new CreateLabelRequest(name, color));

    public Task RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        SendAsync(HttpMethod.Put, $"{Board(boardId)}/labels/{labelId}", new RenameLabelRequest(name));

    public Task CreateListAsync(Guid boardId, string name) =>
        SendAsync(HttpMethod.Post, $"{Board(boardId)}/lists", new CreateListRequest(name));

    public Task RenameListAsync(Guid boardId, Guid listId, string name) =>
        SendAsync(HttpMethod.Put, $"{Board(boardId)}/lists/{listId}", new RenameListRequest(name));

    public Task MoveListAsync(Guid boardId, Guid listId, int position) =>
        SendAsync(HttpMethod.Post, $"{Board(boardId)}/lists/{listId}/move", new MoveListRequest(position));

    public Task CreateCardAsync(Guid boardId, Guid listId, string title) =>
        SendAsync(HttpMethod.Post, $"{Board(boardId)}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<CardDetail> GetCardAsync(Guid boardId, Guid cardId) =>
        SendAsync<CardDetail>(HttpMethod.Get, Card(boardId, cardId));

    public Task UpdateCardAsync(Guid boardId, Guid cardId, UpdateCardRequest request) =>
        SendAsync(HttpMethod.Put, Card(boardId, cardId), request);

    public Task MoveCardAsync(Guid boardId, Guid cardId, MoveCardRequest request) =>
        SendAsync(HttpMethod.Post, $"{Card(boardId, cardId)}/move", request);

    public Task ArchiveCardAsync(Guid boardId, Guid cardId) =>
        SendAsync(HttpMethod.Post, $"{Card(boardId, cardId)}/archive");

    public Task RestoreCardAsync(Guid boardId, Guid cardId) =>
        SendAsync(HttpMethod.Post, $"{Card(boardId, cardId)}/restore");

    public Task<List<ArchivedCardDto>> GetArchivedCardsAsync(Guid boardId) =>
        SendAsync<List<ArchivedCardDto>>(HttpMethod.Get, $"{Board(boardId)}/archived-cards");

    private static string Board(Guid boardId) => $"api/boards/{boardId}";

    private static string Card(Guid boardId, Guid cardId) => $"{Board(boardId)}/cards/{cardId}";

    private async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null, bool signInOn401 = true)
    {
        using var response = await RequestAsync(method, url, body, signInOn401);
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new ApiException(response.StatusCode, "The server sent an empty answer.");
    }

    private async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await RequestAsync(method, url, body, signInOn401: true);
    }

    private async Task<HttpResponseMessage> RequestAsync(HttpMethod method, string url, object? body, bool signInOn401)
    {
        using var request = new HttpRequestMessage(method, url);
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
            throw new ApiException(null, "The server cannot be reached. Check your connection and try again.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            // The session has ended. Loading the sign-in page afresh also drops everything held in memory.
            if (response.StatusCode == HttpStatusCode.Unauthorized && signInOn401)
            {
                navigation.NavigateTo("login", forceLoad: true);
            }

            throw new ApiException(response.StatusCode, await ReadMessageAsync(response));
        }
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            if (await response.Content.ReadFromJsonAsync<ApiError>() is { Message: { Length: > 0 } message })
            {
                return message;
            }
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or NotSupportedException)
        {
            // Not an error written by this application.
        }

        return response.StatusCode == HttpStatusCode.Forbidden
            ? "You are not allowed to do that."
            : "Something went wrong. Try again.";
    }
}
