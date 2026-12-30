using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

/// <summary>Shorthands. Each test makes its own board, so that tests do not disturb each other.</summary>
internal static class Api
{
    public static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static async Task<Guid> CreateBoardAsync(this HttpClient client, params string[] lists)
    {
        var response = await client.PostAsJsonAsync("/api/boards", new CreateBoardRequest($"Board {Guid.NewGuid():N}"), Ct);
        response.EnsureSuccessStatusCode();
        var board = (await response.Content.ReadFromJsonAsync<BoardSummary>(Ct))!;

        foreach (var list in lists)
        {
            (await client.PostAsJsonAsync($"/api/boards/{board.Id}/lists", new CreateListRequest(list), Ct))
                .EnsureSuccessStatusCode();
        }

        return board.Id;
    }

    public static async Task<BoardDto> GetBoardAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}", Ct))!;

    public static async Task<Guid> AddCardAsync(this HttpClient client, Guid boardId, Guid listId, string title)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/boards/{boardId}/lists/{listId}/cards", new CreateCardRequest(title), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardSummary>(Ct))!.Id;
    }

    public static async Task<CardDetail> GetCardAsync(this HttpClient client, Guid boardId, Guid cardId) =>
        (await client.GetFromJsonAsync<CardDetail>($"/api/boards/{boardId}/cards/{cardId}", Ct))!;

    public static Task<HttpResponseMessage> SaveCardAsync(
        this HttpClient client, Guid boardId, CardDetail card, MoveCardRequest? move = null) =>
        client.PutAsJsonAsync(
            $"/api/boards/{boardId}/cards/{card.Id}",
            new UpdateCardRequest(card.Title, card.Description, card.DueDate, card.LabelIds, card.AssigneeIds,
                card.Checklist, card.Version, move),
            Ct);

    public static async Task MoveCardAsync(
        this HttpClient client, Guid boardId, Guid cardId, Guid listId, Guid? before = null)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/boards/{boardId}/cards/{cardId}/move", new MoveCardRequest(listId, before), Ct);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    public static string[] Titles(this ListDto list) => [.. list.Cards.Select(c => c.Title)];
}
