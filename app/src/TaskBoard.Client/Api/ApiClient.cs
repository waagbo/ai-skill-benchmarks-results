using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>
/// The requests to the server. All of them throw <see cref="ApiException"/> if they fail. The browser sends
/// the sign-in cookie by itself. A session that has ended leads to the sign-in page.
/// </summary>
public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    /// <summary>The signed-in user, or null.</summary>
    public async Task<CurrentUser?> GetCurrentUserAsync()
    {
        using var response = await SendAsync(HttpMethod.Get, "api/auth/me");
        return response.StatusCode == HttpStatusCode.Unauthorized ? null : await ReadAsync<CurrentUser>(response);
    }

    public async Task<CurrentUser> SignInAsync(string email, string password)
    {
        using var response = await SendAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));
        return await ReadAsync<CurrentUser>(response);
    }

    public Task SignOutAsync() => CallAsync(HttpMethod.Post, "api/auth/logout");

    public Task<List<BoardSummary>> GetBoardsAsync() => CallAsync<List<BoardSummary>>(HttpMethod.Get, "api/boards");

    public Task<BoardSummary> CreateBoardAsync(string name) =>
        CallAsync<BoardSummary>(HttpMethod.Post, "api/boards", new CreateBoardRequest(name));

    public Task<BoardDetails> GetBoardAsync(Guid boardId) =>
        CallAsync<BoardDetails>(HttpMethod.Get, Board(boardId));

    public Task DeleteBoardAsync(Guid boardId) => CallAsync(HttpMethod.Delete, Board(boardId));

    public Task<MemberInfo> AddMemberAsync(Guid boardId, string email) =>
        CallAsync<MemberInfo>(HttpMethod.Post, $"{Board(boardId)}/members", new AddMemberRequest(email));

    public Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        CallAsync(HttpMethod.Delete, $"{Board(boardId)}/members/{userId}");

    public Task<LabelInfo> CreateLabelAsync(Guid boardId, string name, LabelColor color) =>
        CallAsync<LabelInfo>(HttpMethod.Post, $"{Board(boardId)}/labels", new CreateLabelRequest(name, color));

    public Task<LabelInfo> RenameLabelAsync(Guid boardId, Guid labelId, string name) =>
        CallAsync<LabelInfo>(HttpMethod.Put, $"{Board(boardId)}/labels/{labelId}", new RenameLabelRequest(name));

    public Task CreateListAsync(Guid boardId, string name) =>
        CallAsync(HttpMethod.Post, $"{Board(boardId)}/lists", new CreateListRequest(name));

    public Task RenameListAsync(Guid boardId, Guid listId, string name) =>
        CallAsync(HttpMethod.Put, $"{Board(boardId)}/lists/{listId}", new RenameListRequest(name));

    public Task MoveListAsync(Guid boardId, Guid listId, Guid? beforeListId) =>
        CallAsync(HttpMethod.Put, $"{Board(boardId)}/lists/{listId}/position", new MoveListRequest(beforeListId));

    public Task CreateCardAsync(Guid boardId, Guid listId, string title) =>
        CallAsync(HttpMethod.Post, $"{Board(boardId)}/lists/{listId}/cards", new CreateCardRequest(title));

    public Task<CardDetails> GetCardAsync(Guid boardId, Guid cardId) =>
        CallAsync<CardDetails>(HttpMethod.Get, Card(boardId, cardId));

    public Task<CardDetails> SaveCardAsync(Guid boardId, Guid cardId, SaveCardRequest request) =>
        CallAsync<CardDetails>(HttpMethod.Put, Card(boardId, cardId), request);

    public Task MoveCardAsync(Guid boardId, Guid cardId, MoveCardRequest request) =>
        CallAsync(HttpMethod.Put, $"{Card(boardId, cardId)}/position", request);

    public Task ArchiveCardAsync(Guid boardId, Guid cardId) => CallAsync(HttpMethod.Delete, Card(boardId, cardId));

    public Task<List<ArchivedCard>> GetArchivedCardsAsync(Guid boardId) =>
        CallAsync<List<ArchivedCard>>(HttpMethod.Get, $"{Board(boardId)}/archived-cards");

    public Task RestoreCardAsync(Guid boardId, Guid cardId) =>
        CallAsync(HttpMethod.Post, $"{Card(boardId, cardId)}/restore");

    private static string Board(Guid boardId) => $"api/boards/{boardId}";

    private static string Card(Guid boardId, Guid cardId) => $"{Board(boardId)}/cards/{cardId}";

    private async Task CallAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendAsync(method, url, body);
        await EnsureSuccessAsync(response);
    }

    private async Task<T> CallAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendAsync(method, url, body);
        return await ReadAsync<T>(response);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
        };

        try
        {
            return await http.SendAsync(request);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(null, "Could not reach the server. Check your connection and try again.");
        }
    }

    private async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var path = response.RequestMessage?.RequestUri?.AbsolutePath;
        if (response.StatusCode == HttpStatusCode.Unauthorized && path?.EndsWith("/api/auth/login") != true)
        {
            // A full load, so that nothing of the old session stays in memory. After signing in again, the
            // user is back on the same page.
            var page = "/" + navigation.ToBaseRelativePath(navigation.Uri);
            navigation.NavigateTo($"login?returnUrl={Uri.EscapeDataString(page)}", forceLoad: true);
        }

        throw new ApiException(response.StatusCode, await MessageAsync(response));
    }

    /// <summary>What the problem details of the server say, or a general text.</summary>
    private static async Task<string> MessageAsync(HttpResponseMessage response)
    {
        Problem? problem = null;
        try
        {
            problem = await response.Content.ReadFromJsonAsync<Problem>();
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            // Not problem details.
        }

        if (problem?.Errors is { Count: > 0 } errors)
        {
            return string.Join(" ", errors.Values.SelectMany(messages => messages));
        }

        return problem?.Detail ?? response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Your session has ended. Sign in again.",
            HttpStatusCode.NotFound => "This is no longer there, or you no longer have access to it.",
            HttpStatusCode.Forbidden => "You are not allowed to do this.",
            _ => "Something went wrong. Try again.",
        };
    }

    private sealed record Problem(string? Detail, Dictionary<string, string[]>? Errors);
}
