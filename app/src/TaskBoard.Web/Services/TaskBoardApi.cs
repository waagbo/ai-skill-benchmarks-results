using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using TaskBoard.Shared;

namespace TaskBoard.Web.Services;

public sealed class ApiException(string message) : Exception(message);

/// <summary>Small typed wrapper over the board HTTP API.</summary>
public sealed class TaskBoardApi(HttpClient http)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AuthUserDto?> GetMeAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "api/auth/me");
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<AuthUserDto>(JsonOptions);
    }

    public async Task<AuthUserDto> LoginAsync(string email, string password)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));
        await EnsureSuccessAsync(response);
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
        return login.User;
    }

    public async Task LogoutAsync()
    {
        using var response = await SendAsync(HttpMethod.Post, "api/auth/logout");
        // Signing out locally is always the right outcome, even if the call fails.
    }

    public async Task<IReadOnlyList<BoardSummaryDto>> GetBoardsAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "api/boards");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<List<BoardSummaryDto>>(JsonOptions) ?? [];
    }

    public async Task<BoardDto> CreateBoardAsync(string name)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<BoardDto>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
    }

    public async Task<BoardDto?> GetBoardAsync(Guid boardId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"api/boards/{boardId}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<BoardDto>(JsonOptions);
    }

    public async Task<ListDto> CreateListAsync(Guid boardId, string name)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/boards/{boardId}/lists", new CreateListRequest(name));
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<ListDto>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
    }

    public async Task RenameListAsync(Guid listId, string name)
    {
        using var response = await SendAsync(HttpMethod.Patch, $"api/lists/{listId}", new RenameListRequest(name));
        await EnsureSuccessAsync(response);
    }

    public async Task MoveListAsync(Guid listId, int offset)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/lists/{listId}/move", new MoveListRequest(offset));
        await EnsureSuccessAsync(response);
    }

    public async Task<CardDto> CreateCardAsync(Guid listId, string title)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/lists/{listId}/cards", new CreateCardRequest(title));
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<CardDto>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
    }

    public async Task<CardDto> UpdateCardAsync(Guid cardId, UpdateCardRequest request)
    {
        using var response = await SendAsync(HttpMethod.Patch, $"api/cards/{cardId}", request);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<CardDto>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
    }

    public async Task MoveCardAsync(Guid cardId, Guid toListId, int toIndex)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/cards/{cardId}/move", new MoveCardRequest(toListId, toIndex));
        await EnsureSuccessAsync(response);
    }

    public async Task DeleteCardAsync(Guid cardId)
    {
        using var response = await SendAsync(HttpMethod.Delete, $"api/cards/{cardId}");
        await EnsureSuccessAsync(response);
    }

    public async Task<IReadOnlyList<BoardMemberDto>> GetMembersAsync(Guid boardId)
    {
        using var response = await SendAsync(HttpMethod.Get, $"api/boards/{boardId}/members");
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<List<BoardMemberDto>>(JsonOptions) ?? [];
    }

    public async Task<BoardMemberDto> AddMemberAsync(Guid boardId, string email)
    {
        using var response = await SendAsync(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest(email));
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<BoardMemberDto>(JsonOptions)
            ?? throw new ApiException("The server returned an empty response.");
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string uri, object? body = null)
    {
        var request = new HttpRequestMessage(method, uri);
        request.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType(), options: JsonOptions);
        }

        return await http.SendAsync(request);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        ApiError? error = null;
        try
        {
            error = await response.Content.ReadFromJsonAsync<ApiError>(JsonOptions);
        }
        catch (JsonException)
        {
            // The response body was not the API's error shape.
        }

        throw new ApiException(error?.Message ?? $"The request failed ({(int)response.StatusCode}).");
    }
}
