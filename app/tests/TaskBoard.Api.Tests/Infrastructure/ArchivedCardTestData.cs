using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Archived cards for tests.</summary>
public static class ArchivedCardTestData
{
    /// <summary>What "Remove card" sends from a dialog that opened with the Card like this.</summary>
    public static Task<HttpResponseMessage> ArchiveCardAsync(this HttpClient browser, Guid boardId, CardDto card) =>
        browser.PostAsJsonAsync(
            $"/api/boards/{boardId}/cards/{card.Id}/archive", new ArchiveCardRequest { Version = card.Version });

    public static Task<HttpResponseMessage> RestoreCardAsync(this HttpClient browser, Guid boardId, Guid cardId) =>
        browser.PostAsync($"/api/boards/{boardId}/cards/{cardId}/restore", null);

    public static async Task<IReadOnlyList<ArchivedCardDto>> GetArchivedCardsAsync(
        this HttpClient browser, Guid boardId) =>
        (await browser.GetFromJsonAsync<ArchivedCardDto[]>($"/api/boards/{boardId}/archived-cards"))!;
}
