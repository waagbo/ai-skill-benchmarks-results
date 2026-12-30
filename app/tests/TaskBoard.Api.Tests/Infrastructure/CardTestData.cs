using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Cards for tests.</summary>
public static class CardTestData
{
    /// <summary>A new Card at the bottom of the List, added by the User signed in on this browser.</summary>
    public static async Task<CardDto> AddCardAsync(
        this HttpClient browser, Guid boardId, Guid listId, string title = "Test card")
    {
        var response = await browser.PostAsJsonAsync(
            $"/api/boards/{boardId}/lists/{listId}/cards", new AddCardRequest(title));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CardDto>())!;
    }

    /// <summary>The Cards of the List as the Board shows them, from top to bottom.</summary>
    public static async Task<IReadOnlyList<CardDto>> GetCardsAsync(
        this HttpClient browser, Guid boardId, Guid listId) =>
        [.. (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!.Cards.Where(c => c.ListId == listId)];

    /// <summary>The Card as the card dialog reads it.</summary>
    public static async Task<CardDto> GetCardAsync(this HttpClient browser, Guid boardId, Guid cardId) =>
        (await browser.GetFromJsonAsync<CardDto>($"/api/boards/{boardId}/cards/{cardId}"))!;

    /// <summary>What the card dialog's Save sends.</summary>
    public static Task<HttpResponseMessage> SaveCardAsync(
        this HttpClient browser, Guid boardId, Guid cardId, SaveCardRequest request) =>
        browser.PutAsJsonAsync($"/api/boards/{boardId}/cards/{cardId}", request);
}
