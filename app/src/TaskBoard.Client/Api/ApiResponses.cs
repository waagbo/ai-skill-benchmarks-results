using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TaskBoard.Client.Api;

/// <summary>A refused request. The message is meant for the User.</summary>
public sealed class ApiException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status => status;
}

public static class ApiResponses
{
    private sealed record Problem(string? Detail);

    public static async Task<HttpResponseMessage> EnsureSucceededAsync(this HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        string? detail = null;
        try
        {
            detail = (await response.Content.ReadFromJsonAsync<Problem>())?.Detail;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // Not a problem response; fall back to the general message.
        }

        throw new ApiException(response.StatusCode, detail ?? "Something went wrong. Try again.");
    }

    public static async Task<HttpResponseMessage> EnsureSucceededAsync(this Task<HttpResponseMessage> request) =>
        await (await request).EnsureSucceededAsync();

    public static async Task<T> ReadAsync<T>(this Task<HttpResponseMessage> request) =>
        (await (await request.EnsureSucceededAsync()).Content.ReadFromJsonAsync<T>())!;
}
