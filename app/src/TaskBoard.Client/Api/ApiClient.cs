using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.Client.Api;

/// <summary>The server's API as typed calls, one file per area (<c>ApiClient.Session.cs</c>, ...).</summary>
public sealed partial class ApiClient(HttpClient http)
{
    /// <summary>The part of the server's problem details that says why it refused.</summary>
    private sealed record Refusal(string Detail);

    /// <summary>Null when the server made the change. Why not, when it answers with one of these statuses.</summary>
    private static async Task<string?> RefusalOfAsync(HttpResponseMessage response, params HttpStatusCode[] refusals)
    {
        if (refusals.Contains(response.StatusCode))
            return (await response.Content.ReadFromJsonAsync<Refusal>())!.Detail;
        response.EnsureSuccessStatusCode();
        return null;
    }

    /// <summary>The same for a change to a Card, which may also be gone.</summary>
    private static async Task<string?> CardRefusalOfAsync(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.NotFound
            ? "This card is no longer on the board."
            : await RefusalOfAsync(response, HttpStatusCode.Conflict, HttpStatusCode.BadRequest);

    /// <summary>Accepts NotFound: what was to be changed is gone, or someone else has made the change already.</summary>
    private static void EnsureDoneOrGone(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.NotFound)
            response.EnsureSuccessStatusCode();
    }
}
