using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Card requests as the client application sends them.</summary>
public static class CardClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A new Board of the client's own, with these Lists.</summary>
    public static async Task<(Guid Board, ListView[] Lists)> CreateBoardWithListsAsync(
        this HttpClient client, params string[] names)
    {
        var board = (await client.CreateBoardAsync()).Id;
        var lists = new List<ListView>();
        foreach (var name in names)
        {
            lists.Add(await client.AddListAsync(board, name));
        }

        return (board, lists.ToArray());
    }

    public static Task<HttpResponseMessage> PostCardAsync(this HttpClient client, Guid boardId, Guid listId, string? title) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards", new { listId, title }, Ct);

    /// <summary>Adds a Card, for a test to work on.</summary>
    public static async Task<CardData> AddCardAsync(this HttpClient client, Guid boardId, Guid listId, string title)
    {
        var response = await client.PostCardAsync(boardId, listId, title);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardData>(Ct))!;
    }

    /// <summary>A Card as the dialog opens it.</summary>
    public static async Task<CardData> GetCardAsync(this HttpClient client, Guid boardId, Guid cardId) =>
        (await client.GetFromJsonAsync<CardData>($"/api/boards/{boardId}/cards/{cardId}", Ct))!;

    /// <summary>Saves the whole Card, with the version it was read with.</summary>
    public static Task<HttpResponseMessage> PutCardAsync(this HttpClient client, Guid boardId, CardData card) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/cards/{card.Id}", card, Ct);

    public static Task<HttpResponseMessage> MoveCardAsync(
        this HttpClient client, Guid boardId, Guid cardId, Guid listId, Guid? before) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{cardId}/move", new { listId, beforeCardId = before }, Ct);

    /// <summary>The titles of a List's Cards, top to bottom, as the Board page gets them.</summary>
    public static async Task<IEnumerable<string>> CardTitlesAsync(this HttpClient client, Guid boardId, Guid listId) =>
        (await client.GetBoardAsync(boardId)).Cards.Where(card => card.ListId == listId).Select(card => card.Title);
}
