using System.Net.Http.Json;
using TaskBoard.Contracts;
using TaskBoard.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>Label requests as the client application sends them.</summary>
public static class LabelClient
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static Task<HttpResponseMessage> PostLabelAsync(
        this HttpClient client, Guid boardId, string? name, LabelColour colour = LabelColour.Teal) =>
        client.PostAsJsonAsync($"/api/boards/{boardId}/labels", new { name, colour }, Ct);

    /// <summary>Adds a Label, for a test to work on.</summary>
    public static async Task<LabelView> AddLabelAsync(
        this HttpClient client, Guid boardId, string name, LabelColour colour = LabelColour.Teal)
    {
        var response = await client.PostLabelAsync(boardId, name, colour);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<LabelView>(Ct))!;
    }

    public static Task<HttpResponseMessage> RenameLabelAsync(this HttpClient client, Guid boardId, Guid labelId, string? name) =>
        client.PutAsJsonAsync($"/api/boards/{boardId}/labels/{labelId}", new { name }, Ct);

    /// <summary>The names of a Card's Labels, in the order the Card shows them.</summary>
    public static async Task<IEnumerable<string>> CardLabelNamesAsync(this HttpClient client, Guid boardId, Guid cardId)
    {
        var view = await client.GetBoardAsync(boardId);
        return view.Cards.Single(card => card.Id == cardId).LabelIds
            .Select(id => view.Labels.Single(label => label.Id == id).Name);
    }
}
