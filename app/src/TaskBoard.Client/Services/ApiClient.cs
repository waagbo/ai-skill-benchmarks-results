using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>A failed call, with a message that can be shown to the user.</summary>
public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status => status;
}

public sealed class ApiClient(HttpClient http)
{
    /// <summary>Raised when the server no longer accepts the session.</summary>
    public event Action? SessionEnded;

    public Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url);

    public async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendCoreAsync(method, url, body);
        return await response.Content.ReadFromJsonAsync<T>()
            ?? throw new ApiException(response.StatusCode, "The server sent an empty answer.");
    }

    public async Task SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var response = await SendCoreAsync(method, url, body);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add(ApiHeaders.Client, "web");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException(null, "The server cannot be reached. Check your connection and try again.");
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            // A rejected sign-in is also a 401, but there is no session to end then.
            if (response.StatusCode == HttpStatusCode.Unauthorized && url != "api/auth/login")
            {
                SessionEnded?.Invoke();
            }

            throw new ApiException(response.StatusCode, await ReadMessageAsync(response));
        }
    }

    private static async Task<string> ReadMessageAsync(HttpResponseMessage response)
    {
        try
        {
            using var problem = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
            if (problem.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { } message)
            {
                return message;
            }
        }
        catch (JsonException)
        {
            // Not a problem document; fall back to the general message.
        }

        return $"Something went wrong ({(int)response.StatusCode}). Try again.";
    }
}
