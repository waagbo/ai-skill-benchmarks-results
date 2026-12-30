using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TaskBoard.Client.Services;

/// <summary>The outcome of a request. <see cref="Error"/> is a sentence for the user, null when all went well.</summary>
public record ApiResult<T>(HttpStatusCode? Status, T? Value, string? Error)
{
    public bool Ok => Error is null;
}

public class ApiClient(HttpClient http, Session session)
{
    public Task<ApiResult<T>> Get<T>(string url) => Send<T>(HttpMethod.Get, url, null);
    public Task<ApiResult<object>> Post(string url, object? body = null) => Send<object>(HttpMethod.Post, url, body);
    public Task<ApiResult<T>> Post<T>(string url, object body) => Send<T>(HttpMethod.Post, url, body);
    public Task<ApiResult<object>> Put(string url, object body) => Send<object>(HttpMethod.Put, url, body);
    public Task<ApiResult<object>> Delete(string url) => Send<object>(HttpMethod.Delete, url, null);

    private async Task<ApiResult<T>> Send<T>(HttpMethod method, string url, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
            {
                request.Content = JsonContent.Create(body, body.GetType());
            }

            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var value = response.StatusCode == HttpStatusCode.NoContent
                    ? default
                    : await response.Content.ReadFromJsonAsync<T>();
                return new(response.StatusCode, value, null);
            }

            // The sign-in has ended. Changing the state sends the user to the sign-in page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && session.User is not null)
            {
                session.Set(null);
            }

            return new(response.StatusCode, default, await ReadError(response));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return new(null, default, "Could not reach the server. Try again.");
        }
    }

    private static async Task<string> ReadError(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { } text)
            {
                return text;
            }
        }
        catch (JsonException)
        {
        }

        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => "This no longer exists, or you no longer have access to it.",
            HttpStatusCode.Forbidden => "Only the owner of the board can do this.",
            HttpStatusCode.Unauthorized => "You are not signed in.",
            _ => "Something went wrong. Try again.",
        };
    }
}
