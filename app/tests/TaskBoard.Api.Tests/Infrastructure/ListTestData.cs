using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Lists for tests.</summary>
public static class ListTestData
{
    /// <summary>A new List on the Board, added by the User signed in on this browser.</summary>
    public static async Task<BoardListDto> AddListAsync(this HttpClient browser, Guid boardId, string name = "Test list")
    {
        var response = await browser.PostAsJsonAsync($"/api/boards/{boardId}/lists", new AddListRequest(name));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardListDto>())!;
    }

    public static Task<HttpResponseMessage> RemoveListAsync(this HttpClient browser, Guid boardId, Guid listId) =>
        browser.DeleteAsync($"/api/boards/{boardId}/lists/{listId}");

    /// <summary>The Board's Lists as the Board shows them, in their order.</summary>
    public static async Task<IReadOnlyList<BoardListDto>> GetListsAsync(this HttpClient browser, Guid boardId) =>
        (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!.Lists;
}
