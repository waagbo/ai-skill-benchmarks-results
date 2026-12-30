using System.Net.Http.Json;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Api.Tests.Infrastructure;

/// <summary>Labels for tests.</summary>
public static class LabelTestData
{
    /// <summary>The Board's Labels as the Board shows them.</summary>
    public static async Task<IReadOnlyList<LabelDto>> GetLabelsAsync(this HttpClient browser, Guid boardId) =>
        (await browser.GetFromJsonAsync<BoardDto>($"/api/boards/{boardId}"))!.Labels;

    public static Task<HttpResponseMessage> RenameLabelAsync(
        this HttpClient browser, Guid boardId, Guid labelId, string name) =>
        browser.PutAsJsonAsync($"/api/boards/{boardId}/labels/{labelId}", new RenameLabelRequest(name));
}
