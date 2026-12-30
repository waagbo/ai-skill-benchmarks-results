using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TaskBoard.Client.Services;

/// <param name="Status">Null when no answer came at all.</param>
/// <param name="Error">What to tell the user. Null when the call succeeded.</param>
public record ApiResult<T>(HttpStatusCode? Status, T? Value, string? Error)
{
    public bool Ok => Error is null;
}

/// <summary>Calls the server, and turns every failure into a message instead of an exception.</summary>
public class ApiClient(HttpClient http)
{
    private const string Unreachable = "The server could not be reached. Try again in a moment.";

    public Task<ApiResult<T>> GetAsync<T>(string url) =>
        SendAsync(() => http.GetAsync(url), ReadAsync<T>);

    public Task<ApiResult<T>> PostAsync<T>(string url, object body) =>
        SendAsync(() => http.PostAsJsonAsync(url, body), ReadAsync<T>);

    public Task<ApiResult<bool>> PostAsync(string url, object? body = null) =>
        SendAsync(() => http.PostAsJsonAsync(url, body ?? new { }), Done);

    public Task<ApiResult<bool>> PutAsync(string url, object body) =>
        SendAsync(() => http.PutAsJsonAsync(url, body), Done);

    public Task<ApiResult<bool>> DeleteAsync(string url) =>
        SendAsync(() => http.DeleteAsync(url), Done);

    private static Task<bool> Done(HttpContent content) => Task.FromResult(true);

    private static async Task<T> ReadAsync<T>(HttpContent content) => (await content.ReadFromJsonAsync<T>())!;

    private static async Task<ApiResult<T>> SendAsync<T>(
        Func<Task<HttpResponseMessage>> send, Func<HttpContent, Task<T>> read)
    {
        try
        {
            using var response = await send();
            return response.IsSuccessStatusCode
                ? new(response.StatusCode, await read(response.Content), null)
                : new(response.StatusCode, default, await MessageAsync(response));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new(null, default, Unreachable);
        }
    }

    private static async Task<string> MessageAsync(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized && response.Content.Headers.ContentLength is null or 0)
        {
            return "You are signed out. Sign in again in another tab, then try again.";
        }

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return "This no longer exists, or you no longer have access to it.";
        }

        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { } message)
            {
                return message;
            }
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
        }

        return "Something went wrong. Try again in a moment.";
    }
}
