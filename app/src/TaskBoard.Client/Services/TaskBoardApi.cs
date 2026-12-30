using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

public sealed class TaskBoardApi(HttpClient http)
{
    public async Task<List<BoardSummaryDto>> GetBoardsAsync()
    {
        using var response = await http.GetAsync("api/boards");
        await ApiError.ThrowIfFailure(response);
        return await response.Content.ReadFromJsonAsync<List<BoardSummaryDto>>() ?? [];
    }

    public async Task<BoardDto> GetBoardAsync(Guid boardId)
    {
        using var response = await http.GetAsync($"api/boards/{boardId}");
        await ApiError.ThrowIfFailure(response);
        return await response.Content.ReadFromJsonAsync<BoardDto>()
            ?? throw new InvalidOperationException("The server returned an empty board.");
    }

    public async Task<BoardSummaryDto> CreateBoardAsync(string name) =>
        await Send<BoardSummaryDto>(HttpMethod.Post, "api/boards", new CreateBoardRequest { Name = name });

    public async Task<TaskListDto> AddListAsync(Guid boardId, string name) =>
        await Send<TaskListDto>(HttpMethod.Post, $"api/boards/{boardId}/lists", new CreateListRequest { Name = name });

    public async Task RenameListAsync(Guid boardId, Guid listId, string name) =>
        await SendWithoutResult(HttpMethod.Put, $"api/boards/{boardId}/lists/{listId}", new UpdateListRequest { Name = name });

    public async Task ReorderListsAsync(Guid boardId, List<Guid> listIds) =>
        await SendWithoutResult(HttpMethod.Put, $"api/boards/{boardId}/lists/reorder", new ReorderListsRequest { ListIds = listIds });

    public async Task<CardDto> AddCardAsync(Guid boardId, Guid listId, string title) =>
        await Send<CardDto>(HttpMethod.Post, $"api/boards/{boardId}/cards", new CreateCardRequest
        {
            ListId = listId,
            Title = title
        });

    public async Task<CardDto> UpdateCardAsync(Guid boardId, Guid cardId, UpdateCardRequest request) =>
        await Send<CardDto>(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}", request);

    public async Task MoveCardAsync(Guid boardId, Guid cardId, Guid listId, int position) =>
        await SendWithoutResult(HttpMethod.Put, $"api/boards/{boardId}/cards/{cardId}/move", new MoveCardRequest
        {
            ListId = listId,
            Position = position
        });

    public async Task DeleteCardAsync(Guid boardId, Guid cardId) =>
        await SendWithoutResult(HttpMethod.Delete, $"api/boards/{boardId}/cards/{cardId}");

    public async Task<UserDto> AddMemberAsync(Guid boardId, string email) =>
        await Send<UserDto>(HttpMethod.Post, $"api/boards/{boardId}/members", new AddMemberRequest { Email = email });

    public async Task RemoveMemberAsync(Guid boardId, Guid userId) =>
        await SendWithoutResult(HttpMethod.Delete, $"api/boards/{boardId}/members/{userId}");

    public async Task<LabelDto> CreateLabelAsync(Guid boardId, string name, string color) =>
        await Send<LabelDto>(HttpMethod.Post, $"api/boards/{boardId}/labels", new CreateLabelRequest
        {
            Name = name,
            Color = color
        });

    private async Task SendWithoutResult(HttpMethod method, string url, object? body = null)
    {
        using var response = await Send(method, url, body);
    }

    private async Task<T> Send<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await Send(method, url, body);
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new InvalidOperationException("The server returned an empty response.");
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        var response = await http.SendAsync(request);
        try
        {
            await ApiError.ThrowIfFailure(response);
            return response;
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }
}
