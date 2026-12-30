using System.Net.Http.Json;
using TaskBoard.Contracts;

namespace TaskBoard.Api.Tests;

/// <summary>Removing and restoring Cards, as the client application sends them.</summary>
public static class ArchiveClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> ArchiveCardAsync(this HttpClient client, Guid boardId, Guid cardId) =>
        client.PostAsync($"/api/boards/{boardId}/cards/{cardId}/archive", null, Ct);

    public static async Task<List<ArchivedCard>> ArchivedCardsAsync(this HttpClient client, Guid boardId) =>
        (await client.GetFromJsonAsync<List<ArchivedCard>>($"/api/boards/{boardId}/cards/archived", Ct))!;

    public static Task<HttpResponseMessage> RestoreCardAsync(
        this HttpClient client, Guid boardId, Guid cardId, Guid? listId = null) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/cards/{cardId}/restore", new { listId }, Ct);
}
