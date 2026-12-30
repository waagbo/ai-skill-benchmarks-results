using System.Net.Http.Json;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Support;

public static class BoardRequests
{
    public static Task<List<BoardSummary>> BoardsAsync(this ApiSession session) =>
        session.GetAsync<List<BoardSummary>>("/api/boards");

    public static async Task<BoardDetails> BoardAsync(this ApiSession session, Guid id) =>
        await session.GetAsync<BoardDetails>($"/api/boards/{id}");

    /// <summary>The seeded "Website relaunch" Board.</summary>
    public static async Task<BoardDetails> SeededBoardAsync(this ApiSession session) =>
        await session.BoardAsync((await session.BoardsAsync()).Single(b => b.Name == Seed.Board).Id);

    /// <summary>A new, empty Board owned by the session's User; use one to keep a test independent.</summary>
    public static async Task<BoardDetails> CreateBoardAsync(this ApiSession session, string name)
    {
        var response = await session.PostAsync("/api/boards", new CreateBoardRequest(name));
        response.EnsureSuccessStatusCode();
        var created = (await response.Content.ReadFromJsonAsync<BoardSummary>())!;
        return await session.BoardAsync(created.Id);
    }
}
