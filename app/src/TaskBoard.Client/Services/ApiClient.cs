using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Client.State;

namespace TaskBoard.Client.Services;

public sealed record ApiResult<T>(T? Value, HttpStatusCode Status, string? Error)
{
    public bool Ok => Error is null;
}

public sealed record Nothing;

/// <summary>The only way the client talks to the server.</summary>
public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    public Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public Task<ApiResult<T>> PostAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Post, url, body);

    public Task<ApiResult<Nothing>> PostAsync(string url, object? body = null) => SendAsync<Nothing>(HttpMethod.Post, url, body);

    public Task<ApiResult<Nothing>> PutAsync(string url, object body) => SendAsync<Nothing>(HttpMethod.Put, url, body);

    public Task<ApiResult<Nothing>> DeleteAsync(string url) => SendAsync<Nothing>(HttpMethod.Delete, url, null);

    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        try
        {
            using var response = await http.SendAsync(request);
            if (response.IsSuccessStatusCode)
            {
                var value = typeof(T) == typeof(Nothing) ? default : await response.Content.ReadFromJsonAsync<T>();
                return new(value, response.StatusCode, null);
            }

            // A session that ended while the page was open leads back to sign-in.
            if (response.StatusCode == HttpStatusCode.Unauthorized && !url.StartsWith("api/auth/", StringComparison.Ordinal))
            {
                var here = navigation.ToBaseRelativePath(navigation.Uri);
                navigation.NavigateTo($"login?returnUrl={Uri.EscapeDataString(here)}", forceLoad: true);
            }

            return new(default, response.StatusCode, ErrorMessages.For(response.StatusCode, await DetailAsync(response)));
        }
        catch (HttpRequestException)
        {
            return new(default, 0, ErrorMessages.Unreachable);
        }
    }

    /// <summary>The message of a problem response: its first validation error, else its detail.</summary>
    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (problem.TryGetProperty("errors", out var errors))
            {
                return errors.EnumerateObject().First().Value[0].GetString();
            }

            return problem.TryGetProperty("detail", out var detail) ? detail.GetString() : null;
        }
        catch (Exception e) when (e is JsonException or NotSupportedException or InvalidOperationException)
        {
            return null;
        }
    }
}
