using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TaskBoard.Client.Services;

public sealed class ApiException(HttpStatusCode? status, string message) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http, Session session)
{
    public const string Unreachable = "Could not reach the server. Check your connection and try again.";

    public Task<T> GetAsync<T>(string uri) => SendAsync<T>(HttpMethod.Get, uri);

    public async Task<T> SendAsync<T>(HttpMethod method, string uri, object? body = null)
    {
        using var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        try
        {
            using var response = await http.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Expire();
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ApiException(response.StatusCode, await ReadErrorAsync(response));
            }

            return await response.Content.ReadFromJsonAsync<T>()
                ?? throw new ApiException(response.StatusCode, "The server sent an empty answer.");
        }
        catch (HttpRequestException)
        {
            throw new ApiException(null, Unreachable);
        }
    }

    /// <summary>Takes the explanation out of a problem-details response.</summary>
    public static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (document.RootElement.TryGetProperty("detail", out var detail) && detail.GetString() is { Length: > 0 } text)
            {
                return text;
            }
        }
        catch (JsonException)
        {
            // Not JSON; fall through to the generic message.
        }

        return response.StatusCode == HttpStatusCode.NotFound
            ? "That no longer exists."
            : $"Something went wrong ({(int)response.StatusCode}). Please try again.";
    }
}
