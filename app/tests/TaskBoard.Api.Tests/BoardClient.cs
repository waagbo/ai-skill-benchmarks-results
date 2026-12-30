using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Board requests as the client application sends them.</summary>
public static class BoardClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<List<BoardSummary>> ListBoardsAsync(this HttpClient client) =>
        (await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct))!;

    public static Task<HttpResponseMessage> PostBoardAsync(this HttpClient client, string? name) =>
        client.PostAsJsonAsync("/api/boards", new { name }, Ct);

    /// <summary>Creates a Board that the signed-in User owns, for a test to work on.</summary>
    public static async Task<BoardSummary> CreateBoardAsync(this HttpClient client, string name = "Test board")
    {
        var response = await client.PostBoardAsync(name);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BoardSummary>(Ct))!;
    }

    public static async Task<BoardView> GetBoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardView>($"/api/boards/{boardId}", Ct))!;

    public static Task<HttpResponseMessage> DeleteBoardAsync(this HttpClient client, Guid boardId) =>
        client.DeleteAsync($"/api/boards/{boardId}", Ct);
}
