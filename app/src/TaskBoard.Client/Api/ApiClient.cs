using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.Client.Api;

/// <summary>The server's API as typed calls, one file per area (<c>ApiClient.Session.cs</c>, ...).</summary>
public sealed partial class ApiClient(HttpClient http)
{
    /// <summary>The part of the server's problem details that says why it refused.</summary>
    private sealed record Refusal(string Detail);

    /// <summary>
    /// What a GET answers. Null for a 404: the thing is gone, or the whole Board is for this User.
    /// </summary>
    private async Task<T?> GetOrNullAsync<T>(string path)
        where T : class
    {
        var response = await http.GetAsync(path);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>
    /// Null when the server made the change. Why not, when it answers with one of these statuses, or with 403: the
    /// User has become a Viewer since the screen was drawn. A 404 says that they have lost the Board since.
    /// </summary>
    private static async Task<string?> RefusalOfAsync(HttpResponseMessage response, params HttpStatusCode[] refusals)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
            return "This board is no longer available.";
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
    /// Accepts NotFound: what was to be changed is gone, or someone else has made the change already. Accepts
    /// Forbidden: the User has become a Viewer. Reading the Board again, which the caller does, shows either.
    /// False for those two, for a caller that has typed text to keep.
    /// </summary>
    private static bool EnsureDoneOrGone(HttpResponseMessage response)
    {
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Forbidden)
            return false;

        response.EnsureSuccessStatusCode();
        return true;
    }
}
