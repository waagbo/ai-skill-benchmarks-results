using System.Net.Http.Json;
using System.Text.Json;

namespace TaskBoard.Client.Services;

/// <summary>Turns a failed response into a sentence for the user.</summary>
public static class ApiError
{
    private sealed record Problem(string? Detail, Dictionary<string, string[]>? Errors);

    public static async Task<string> ReadAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>();
            var message = problem?.Errors is { Count: > 0 } errors
                ? string.Join(" ", errors.SelectMany(e => e.Value))
                : problem?.Detail;
            if (message is not null)
                return message;
        }
        catch (Exception error) when (error is JsonException or NotSupportedException)
        {
            // Not a problem document; fall through to the general message.
        }

        return "Something went wrong. Reload the page and try again.";
    }
}
