using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>A request the server turned down, with a message that can be shown to the user.</summary>
public sealed class ApiException(string message, HttpStatusCode? status = null) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http)
{
    public async Task<UserDto?> GetCurrentUserAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "api/auth/me", allow: HttpStatusCode.Unauthorized);
        return response.IsSuccessStatusCode ? await ReadAsync<UserDto>(response) : null;
    }

    public Task<UserDto> SignInAsync(string email, string password) =>
        RequestAsync<UserDto>(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));

    public async Task SignOutAsync()
    {
        using var response = await SendAsync(HttpMethod.Post, "api/auth/logout");
    }

    public Task<List<BoardSummaryDto>> GetBoardsAsync() =>
        RequestAsync<List<BoardSummaryDto>>(HttpMethod.Get, "api/boards");

    public Task<BoardDto> CreateBoardAsync(string name) =>
        RequestAsync<BoardDto>(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task<BoardDto> GetBoardAsync(Guid boardId) =>
        RequestAsync<BoardDto>(HttpMethod.Get, $"api/boards/{boardId}");

    public Task<BoardDto> AddListAsync(Guid boardId, string name) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/lists", new CreateListRequest(name));

    public Task<BoardDto> RenameListAsync(Guid boardId, Guid listId, string name) =>
        RequestAsync<BoardDto>(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}", new RenameListRequest(name));

    public Task<BoardDto> MoveListAsync(Guid boardId, Guid listId, int position) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/move", new MoveListRequest(position));

    public Task<BoardDto> AddCardAsync(Guid boardId, Guid listId, string title) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<BoardDto> UpdateCardAsync(Guid boardId, Guid cardId, UpdateCardRequest update) =>
        RequestAsync<BoardDto>(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}", update);

    public Task<BoardDto> MoveCardAsync(Guid boardId, Guid cardId, MoveCardRequest move) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/cards/{cardId}/move", move);

    public Task<BoardDto> ArchiveCardAsync(Guid boardId, Guid cardId, ArchiveCardRequest seen) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/cards/{cardId}/archive", seen);

    public Task<BoardDto> RestoreCardAsync(Guid boardId, Guid cardId) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/cards/{cardId}/restore");

    public Task<List<ArchivedCardDto>> GetArchivedCardsAsync(Guid boardId) =>
        RequestAsync<List<ArchivedCardDto>>(HttpMethod.Get, $"api/boards/{boardId}/archived-cards");

    public Task<BoardDto> AddLabelAsync(Guid boardId, string name, LabelColor color) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/labels", new CreateLabelRequest(name, color));

    public Task<BoardDto> RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        RequestAsync<BoardDto>(HttpMethod.Put, $"api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name));

    public async Task DeleteBoardAsync(Guid boardId)
    {
        using var response = await SendAsync(HttpMethod.Delete, $"api/boards/{boardId}");
    }

    public Task<BoardDto> AddMemberAsync(Guid boardId, string email) =>
        RequestAsync<BoardDto>(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));

    public Task<BoardDto> RemoveMemberAsync(Guid boardId, Guid userId) =>
        RequestAsync<BoardDto>(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    private async Task<T> RequestAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendAsync(method, url, body);
        return await ReadAsync<T>(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null, HttpStatusCode? allow = null)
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
            throw new ApiException("Could not reach the server. Check your connection and try again.");
        }

        if (response.IsSuccessStatusCode || response.StatusCode == allow)
        {
            return response;
        }

        using (response)
        {
            throw new ApiException(await DescribeAsync(response), response.StatusCode);
        }
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<T>() ?? throw new ApiException("The server sent an empty answer.");

    private static async Task<string> DescribeAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>();
            if (!string.IsNullOrEmpty(problem?.Detail))
            {
                return problem.Detail;
            }
        }

        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => "That is no longer there, or you do not have access to it.",
            HttpStatusCode.Forbidden => "Only the owner of the board can do that.",
            _ => "Something went wrong. Try again.",
        };
    }

    private sealed record Problem(string? Detail);
}
