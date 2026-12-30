using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.IntegrationTests;

internal static class BoardClient
{
    public static async Task<BoardDto> BoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", TestContext.Current.CancellationToken))!;

    public static async Task<BoardDto> SeededBoardAsync(this HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", TestContext.Current.CancellationToken);
        return await client.BoardAsync(boards!.Single(b => b.Name == "Website relaunch").Id);
    }

    public static CardDto Card(this BoardDto board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    public static ListDto List(this BoardDto board, string name) => board.Lists.Single(l => l.Name == name);
}
