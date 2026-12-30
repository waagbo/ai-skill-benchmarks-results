using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Api;

public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

/// <summary>The only way the client talks to the server.</summary>
public sealed class TaskBoardApi(HttpClient http)
{
    /// <summary>Raised when the server no longer accepts the sign-in.</summary>
    public event Action? SessionEnded;

    public async Task<UserDto?> GetCurrentUser()
    {
        using var response = await Send(HttpMethod.Get, "api/auth/me", expectSession: false);
        return response.StatusCode == HttpStatusCode.Unauthorized ? null : await Read<UserDto>(response);
    }

    public async Task<UserDto> Login(string email, string password)
    {
        using var response = await Send(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password), expectSession: false);
        return await Read<UserDto>(response);
    }

    public Task Logout() => Call(HttpMethod.Post, "api/auth/logout");

    public Task<List<BoardSummaryDto>> GetBoards() => Get<List<BoardSummaryDto>>("api/boards");

    public Task<BoardSummaryDto> CreateBoard(string name) =>
        Call<BoardSummaryDto>(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task<List<DeletedBoardDto>> GetDeletedBoards() => Get<List<DeletedBoardDto>>("api/deleted-boards");

    public Task RestoreBoard(Guid boardId) => Call(HttpMethod.Post, $"api/deleted-boards/{boardId}/restore");

    public Task<BoardDto> GetBoard(Guid boardId) => Get<BoardDto>($"api/boards/{boardId}");

    public Task DeleteBoard(Guid boardId) => Call(HttpMethod.Delete, $"api/boards/{boardId}");

    public Task AddMember(Guid boardId, string email) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task RemoveMember(Guid boardId, Guid userId) =>
        Call(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public Task<LabelDto> CreateLabel(Guid boardId, string name, LabelColor color) =>
        Call<LabelDto>(HttpMethod.Post, $"api/boards/{boardId}/labels", new CreateLabelRequest(name, color));

    public Task RenameLabel(Guid boardId, Guid labelId, string name) =>
        Call(HttpMethod.Put, $"api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name));

    public Task AddList(Guid boardId, string name) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/lists", new CreateListRequest(name));

    public Task RenameList(Guid boardId, Guid listId, string name) =>
        Call(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}", new RenameListRequest(name));

    public Task MoveList(Guid boardId, Guid listId, int position) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(position));

    public Task AddCard(Guid boardId, Guid listId, string title) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<CardDetailDto> GetCard(Guid boardId, Guid cardId) =>
        Get<CardDetailDto>($"api/boards/{boardId}/cards/{cardId}");

    public Task UpdateCard(Guid boardId, Guid cardId, UpdateCardRequest request) =>
        Call(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}", request);

    public Task MoveCard(Guid boardId, Guid cardId, MoveCardRequest request) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/cards/{cardId}/move", request);

    public Task ArchiveCard(Guid boardId, Guid cardId) =>
        Call(HttpMethod.Delete, $"api/boards/{boardId}/cards/{cardId}");

    public Task<List<ArchivedCardDto>> GetArchivedCards(Guid boardId) =>
        Get<List<ArchivedCardDto>>($"api/boards/{boardId}/archived-cards");

    public Task RestoreCard(Guid boardId, Guid cardId) =>
        Call(HttpMethod.Post, $"api/boards/{boardId}/cards/{cardId}/restore");

    private async Task<T> Get<T>(string url)
    {
        using var response = await Send(HttpMethod.Get, url);
        return await Read<T>(response);
    }

    private async Task<T> Call<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await Send(method, url, body);
        return await Read<T>(response);
    }

    private async Task Call(HttpMethod method, string url, object? body = null)
    {
        using var response = await Send(method, url, body);
        await EnsureSuccess(response);
    }

    private async Task<HttpResponseMessage> Send(
        HttpMethod method, string url, object? body = null, bool expectSession = true)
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

        if (expectSession && response.StatusCode == HttpStatusCode.Unauthorized)
        {
            SessionEnded?.Invoke();
        }

        return response;
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        await EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new ApiException(response.StatusCode, "The server sent an empty answer.");
    }

    private static async Task EnsureSuccess(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? message = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/json")
        {
            message = (await response.Content.ReadFromJsonAsync<ErrorDto>())?.Message;
        }

        throw new ApiException(response.StatusCode, message ?? response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your sign-in has ended. Sign in again.",
            HttpStatusCode.Forbidden => "Only the owner of the board can do this.",
            HttpStatusCode.NotFound => "This no longer exists, or you have no access to it.",
            _ => "Something went wrong on the server. Try again.",
        });
    }
}
