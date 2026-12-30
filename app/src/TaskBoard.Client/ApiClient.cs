using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskBoard.Shared;

namespace TaskBoard.Client;

/// <summary>The answer to one call: a value, or a message that says to the user what went wrong.</summary>
public record Answer<T>(T? Value, string? Error, HttpStatusCode? Status)
{
    public bool Ok => Error is null;
}

public class ApiClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public Task<Answer<T>> Get<T>(string url) => Send<T>(HttpMethod.Get, url, null);
    public Task<Answer<object>> Post(string url, object? body = null) => Send<object>(HttpMethod.Post, url, body);
    public Task<Answer<T>> Post<T>(string url, object body) => Send<T>(HttpMethod.Post, url, body);
    public Task<Answer<object>> Put(string url, object body) => Send<object>(HttpMethod.Put, url, body);
    public Task<Answer<object>> Delete(string url) => Send<object>(HttpMethod.Delete, url, null);

    private async Task<Answer<T>> Send<T>(HttpMethod method, string url, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            request.Headers.Add(Api.AntiForgeryHeader, "1");
            if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);
            using var response = await http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return new(default, await Message(response), response.StatusCode);
            if (response.StatusCode == HttpStatusCode.NoContent) return new(default, null, response.StatusCode);
            return new(await response.Content.ReadFromJsonAsync<T>(Json), null, response.StatusCode);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new(default, "The server did not answer. Check your connection and try again.", null);
        }
    }

    private static async Task<string> Message(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>(Json);
            if (problem.TryGetProperty("detail", out var detail) && detail.GetString() is { } text) return text;
        }
        catch (Exception e) when (e is JsonException or HttpRequestException or NotSupportedException) { }
        return response.StatusCode == HttpStatusCode.Unauthorized
            ? "Your session has ended. Sign in again in another tab, then try again."
            : $"The server refused the request ({(int)response.StatusCode}).";
    }
}

/// <summary>Who is signed in, as far as this tab knows.</summary>
public class Session
{
    public UserDto? User { get; private set; }
    public event Action? Changed;

    public void Set(UserDto? user)
    {
        User = user;
        Changed?.Invoke();
    }
}
