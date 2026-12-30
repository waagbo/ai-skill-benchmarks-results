using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Services;

/// <summary>The outcome of a request that changes something.</summary>
public record ApiResult(HttpStatusCode Status, string? Error)
{
    public bool Ok => Error is null;
}

/// <summary>All calls to the board API. A session that has ended leads back to the sign-in page.</summary>
public class BoardApi(HttpClient http, NavigationManager navigation)
{
    public const string Unreachable = "The server cannot be reached. Try again.";

    /// <returns>
    /// The data; or an error message when the server failed or cannot be reached. Both are null when it
    /// does not exist or the user may not see it.
    /// </returns>
    public async Task<(T? Value, string? Error)> TryGetAsync<T>(string url)
        where T : class
    {
        try
        {
            using var response = await http.GetAsync(url);
            if (SignedOut(response) || response.StatusCode == HttpStatusCode.NotFound)
                return (null, null);
            if (!response.IsSuccessStatusCode)
                return (null, await ApiError.ReadAsync(response));

            return (await response.Content.ReadFromJsonAsync<T>(), null);
        }
        catch (HttpRequestException)
        {
            return (null, Unreachable);
        }
    }

    public Task<ApiResult> PostAsync(string url, object body) => SendAsync(HttpMethod.Post, url, body);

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
            SignedOut(response);
            return new ApiResult(
                response.StatusCode,
                response.IsSuccessStatusCode ? null : await ApiError.ReadAsync(response));
        }
        catch (HttpRequestException)
        {
            return new ApiResult(0, Unreachable);
        }
    }

    private bool SignedOut(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return false;

        navigation.NavigateTo("login", forceLoad: true);
        return true;
    }
}
