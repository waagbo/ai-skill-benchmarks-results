using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskBoard.Shared;

namespace TaskBoard.Web.Services;

public class ApiException(string message, HttpStatusCode? status = null) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public class ApiClient(HttpClient http, SessionState session)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public Task<T> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url);
    public Task<T> PostAsync<T>(string url, object? body = null) => SendAsync<T>(HttpMethod.Post, url, body);
    public Task<T> PutAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Put, url, body);
    public Task<T> DeleteAsync<T>(string url) => SendAsync<T>(HttpMethod.Delete, url);

    /// <summary>Sends a request. Returns default for an empty answer, and throws <see cref="ApiException"/> with a readable message.</summary>
    public async Task<T> SendAsync<T>(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add(Csrf.Header, "1");
        if (body is not null) request.Content = JsonContent.Create(body, body.GetType(), options: Json);

        HttpResponseMessage response;
        try { response = await http.SendAsync(request); }
        catch (HttpRequestException) { throw new ApiException("The server cannot be reached. Your change was not saved."); }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NoContent) return default!;
            if (response.IsSuccessStatusCode) return (await response.Content.ReadFromJsonAsync<T>(Json))!;

            // An expired session sends the user to the sign-in page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && url != "api/auth/login") session.Set(null);
            throw new ApiException(await MessageAsync(response), response.StatusCode);
        }
    }

    private static async Task<string> MessageAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("detail", out var detail)) return detail.GetString()!;
        }
        return response.StatusCode switch
        {
            HttpStatusCode.NotFound => "That is no longer available. Reload the page.",
            HttpStatusCode.Forbidden => "You are not allowed to do that.",
            _ => "Something went wrong. Reload the page and try again."
        };
    }
}
