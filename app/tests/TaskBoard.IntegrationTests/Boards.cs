using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>Shortcuts for reading the seeded board through the API.</summary>
internal static class Boards
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<BoardDto> SeededBoardAsync(this HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<BoardSummary[]>("/api/boards", Ct);
        return await client.BoardAsync(boards!.Single(b => b.Name == "Website relaunch").Id);
    }

    public static async Task<BoardDto> BoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", Ct))!;

    public static ListDto List(this BoardDto board, string name) => board.Lists.Single(l => l.Name == name);

    public static CardDto Card(this BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    public static string[] Titles(this BoardDto board, string list) => board.List(list).Cards.Select(c => c.Title).ToArray();
}
