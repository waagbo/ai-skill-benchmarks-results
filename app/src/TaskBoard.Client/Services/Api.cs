using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public sealed record ApiResult(HttpStatusCode Status, string? Error)
{
    public bool Ok => Error is null;
}

/// <param name="Value">Null if there is no such thing, or with an <paramref name="Error"/>.</param>
public sealed record Fetched<T>(T? Value, string? Error) where T : class;

/// <summary>Calls to the server. An expired session leads back to the sign-in page.</summary>
public sealed class Api(HttpClient http, NavigationManager navigation)
{
    private const string Unreachable = "Could not reach the server. Check your connection and try again.";

    public async Task<Fetched<T>> GetAsync<T>(string url) where T : class
    {
        try
        {
            using var response = await http.GetAsync(url);
            if (response.IsSuccessStatusCode)
                return new(await response.Content.ReadFromJsonAsync<T>(), null);

            if (response.StatusCode == HttpStatusCode.Unauthorized)
                navigation.NavigateTo("login");

            // Missing (or not ours) is an answer; anything else is a failure to tell the user about.
            return response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound
                ? new(null, null)
                : new(null, await ReadErrorAsync(response));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return new(null, Unreachable);
        }
    }

    public Task<ApiResult> PostAsync(string url, object? body = null) => SendAsync(HttpMethod.Post, url, body);

    public Task<ApiResult> PutAsync(string url, object body) => SendAsync(HttpMethod.Put, url, body);

    public Task<ApiResult> DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url, null);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType());

        try
        {
            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
                return new(response.StatusCode, null);

            if (response.StatusCode == HttpStatusCode.Unauthorized && url != "api/auth/login")
                navigation.NavigateTo("login");

            return new(response.StatusCode, await ReadErrorAsync(response));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return new(default, Unreachable);
        }
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        if (response.Content.Headers.ContentType?.MediaType == "application/json")
        {
            var error = await response.Content.ReadFromJsonAsync<ApiError>();
            if (!string.IsNullOrEmpty(error?.Message))
                return error.Message;
        }

        return "That did not work. Reload the page and try again.";
    }
}
