using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;

namespace TaskBoard.Api.Tests;

/// <summary>The seeded Board and Cards on it, as tests get at them.</summary>
public static class TestCards
{
    public static async Task<BoardDetails> SeededBoard(HttpClient client)
    {
        var id = (await client.GetFromJsonAsync<BoardSummary[]>("/api/boards"))!.Single(b => b.Name == "Website relaunch").Id;
        return (await client.GetFromJsonAsync<BoardDetails>($"/api/boards/{id}"))!;
    }

    public static async Task<CardFields> Open(HttpClient client, string url) =>
        (await client.GetFromJsonAsync<CardFields>(url))!;

    /// <summary>A Card of its own for one test, at the bottom of the first List (Backlog).</summary>
    /// <returns>The address of the Card.</returns>
    public static async Task<string> NewCard(HttpClient client, string title)
    {
        var board = await SeededBoard(client);
        var response = await client.PostAsJsonAsync(
            $"/api/boards/{board.Id}/lists/{board.Lists[0].Id}/cards", new AddCardRequest(title));
        return response.Headers.Location!.ToString();
    }

    /// <summary>Like <see cref="NewCard"/>, with the fields as the card dialog opens them.</summary>
    public static async Task<(string Url, CardFields Fields)> NewOpenedCard(HttpClient client, string title)
    {
        var url = await NewCard(client, title);
        return (url, await Open(client, url));
    }
}
