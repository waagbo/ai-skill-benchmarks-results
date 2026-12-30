using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Client.Auth;

namespace TaskBoard.Client.Api;

/// <summary>The outcome of a call. <see cref="Error"/> is a sentence that can be shown to the user.</summary>
public record ApiResult(HttpStatusCode Status, string? Error)
{
    public bool Succeeded => Error is null;
}

public sealed record ApiResult<T>(HttpStatusCode Status, string? Error, T? Value) : ApiResult(Status, Error);

/// <summary>Calls the API, turning failures into messages and an expired session into the sign-in page.</summary>
public sealed class ApiClient(HttpClient http, Session session, NavigationManager navigation)
{
    public Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public Task<ApiResult<T>> PostAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Post, url, body);

    public async Task<ApiResult> PostAsync(string url, object? body = null) => await SendAsync<None>(HttpMethod.Post, url, body);

    public async Task<ApiResult> PutAsync(string url, object body) => await SendAsync<None>(HttpMethod.Put, url, body);

    public async Task<ApiResult> DeleteAsync(string url) => await SendAsync<None>(HttpMethod.Delete, url, null);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url);
            if (body is not null)
                request.Content = JsonContent.Create(body, body.GetType());

            using var response = await http.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Forget();
                navigation.NavigateTo("login");
                return new(response.StatusCode, "Sign in again.", default);
            }

            if (!response.IsSuccessStatusCode)
                return new(response.StatusCode, await ReadProblemAsync(response), default);

            var value = typeof(T) == typeof(None) || response.StatusCode == HttpStatusCode.NoContent
                ? default
                : await response.Content.ReadFromJsonAsync<T>();
            return new(response.StatusCode, null, value);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException or JsonException)
        {
            return new(0, "Could not reach the server. Check your connection and try again.", default);
        }
    }

    private static async Task<string> ReadProblemAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json"
            && await response.Content.ReadFromJsonAsync<Problem>() is { Title: { Length: > 0 } title })
        {
            return title;
        }

        return response.StatusCode == HttpStatusCode.NotFound
            ? "This no longer exists, or you no longer have access to it."
            : "Something went wrong on the server. Try again.";
    }

    private sealed record Problem(string? Title);

    private sealed record None;
}
