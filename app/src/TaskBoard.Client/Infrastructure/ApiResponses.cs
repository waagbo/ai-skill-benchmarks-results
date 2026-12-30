using System.Net;
using System.Net.Http.Json;

namespace TaskBoard.Client.Infrastructure;

/// <summary>What to tell the Member when the API does not make a change they asked for.</summary>
public static class ApiResponses
{
    public const string Unreachable = "The server cannot be reached. Please try again.";

    private sealed record Problem(string? Detail);

    /// <summary>Sends a change. Null when it was made, else what to tell the Member.</summary>
    /// <param name="goneIsSuccess">Whether 404 counts as made, because what was to be changed is gone already.</param>
    public static async Task<string?> ErrorOfAsync(Func<Task<HttpResponseMessage>> send, bool goneIsSuccess = false)
    {
        try
        {
            using var response = await send();
            var made = response.IsSuccessStatusCode || (goneIsSuccess && response.StatusCode == HttpStatusCode.NotFound);
            return made ? null : await ReasonAsync(response);
        }
        catch (HttpRequestException)
        {
            return Unreachable;
        }
    }

    /// <summary>What the server said was wrong with a refused request.</summary>
    public static async Task<string> ReasonAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return "That is no longer on the board. Reload the page.";
        }

        var problem = response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            ? await response.Content.ReadFromJsonAsync<Problem>()
            : null;
        return problem?.Detail ?? "The change could not be saved. Please try again.";
    }
}
