using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.Client.Api;

/// <summary>The server's API as typed calls, one file per area (<c>ApiClient.Session.cs</c>, ...).</summary>
public sealed partial class ApiClient(HttpClient http)
{
    /// <summary>The part of the server's problem details that says why it refused.</summary>
    private sealed record Refusal(string Detail);

    /// <summary>
    /// Null when the server made the change. Why not, when it answers with one of these statuses, or that the User's
    /// role does not allow it.
    /// </summary>
    private static async Task<string?> RefusalOfAsync(HttpResponseMessage response, params HttpStatusCode[] refusals)
    {
        if (response.StatusCode == HttpStatusCode.Forbidden || refusals.Contains(response.StatusCode))
            return (await response.Content.ReadFromJsonAsync<Refusal>())!.Detail;
        response.EnsureSuccessStatusCode();
        return null;
    }

    /// <summary>The same for a change to a Card, which may also be gone.</summary>
    private static async Task<string?> CardRefusalOfAsync(HttpResponseMessage response) =>
        response.StatusCode == HttpStatusCode.NotFound
            ? "This card is no longer on the board."
            : await RefusalOfAsync(response, HttpStatusCode.Conflict, HttpStatusCode.BadRequest);

    /// <summary>
    /// True when the change was made. False when others' changes have overtaken it, which the caller's reading of the
    /// Board again shows: what was to be changed is gone, or has been changed like this already (NotFound), or the
    /// User's role no longer allows it (Forbidden). Any other failure throws.
    /// </summary>
    private static bool MadeUnlessOvertaken(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            return false;
        response.EnsureSuccessStatusCode();
        return true;
    }
}
