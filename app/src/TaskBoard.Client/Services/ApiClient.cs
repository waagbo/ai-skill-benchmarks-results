using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Client.State;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public sealed record ApiResult<T>(T? Value, HttpStatusCode Status, string? Error)
{
    public bool Ok => Error is null;
}

public sealed record Nothing;

/// <summary>The only way the client talks to the server.</summary>
public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    /// <summary>How long the page waits for data it asks for by itself.</summary>
    public static readonly TimeSpan FetchPatience = TimeSpan.FromSeconds(4);

    /// <summary>How long something the user does waits for an answer.</summary>
    private static readonly TimeSpan ActionPatience = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Set by a page that may hold typed text: it is told that the session is over and says so itself,
    /// instead of being left for the sign-in page.
    /// </summary>
    public Action? SessionEnded { get; set; }

    public Task<ApiResult<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    /// <summary>
    /// A request the page makes by itself. It does not count as use of the session, is given up after
    /// <paramref name="patience"/> so that it cannot hold back the next one, and never navigates.
    /// </summary>
    public Task<ApiResult<T>> CheckAsync<T>(string url, TimeSpan patience) =>
        SendAsync<T>(HttpMethod.Get, url, null, patience, background: true);

    public Task<ApiResult<T>> PostAsync<T>(string url, object body) => SendAsync<T>(HttpMethod.Post, url, body);

    public Task<ApiResult<Nothing>> PostAsync(string url, object? body = null) => SendAsync<Nothing>(HttpMethod.Post, url, body);

    public Task<ApiResult<Nothing>> PutAsync(string url, object body) => SendAsync<Nothing>(HttpMethod.Put, url, body);

    public Task<ApiResult<Nothing>> DeleteAsync(string url) => SendAsync<Nothing>(HttpMethod.Delete, url, null);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpMethod method, string url, object? body, TimeSpan? patience = null, bool background = false)
    {
        using var request = new HttpRequestMessage(method, url);
        if (background)
        {
            request.Headers.Add(ApiHeaders.Background, "1");
        }

        using var timeout = new CancellationTokenSource(patience ?? ActionPatience);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        try
        {
            using var response = await http.SendAsync(request, timeout.Token);
            if (response.IsSuccessStatusCode)
            {
                var value = typeof(T) == typeof(Nothing) ? default : await response.Content.ReadFromJsonAsync<T>(timeout.Token);
                return new(value, response.StatusCode, null);
            }

            // A session that ended while the page was open leads back to sign-in, unless the page takes it on.
            if (response.StatusCode == HttpStatusCode.Unauthorized && !url.StartsWith("api/auth/", StringComparison.Ordinal))
            {
                if (SessionEnded is { } tell)
                {
                    tell();
                }
                else if (!background)
                {
                    navigation.NavigateTo(ReturnPath.SignIn(navigation.ToBaseRelativePath(navigation.Uri)), forceLoad: true);
                }
            }

            return new(default, response.StatusCode, ErrorMessages.For(response.StatusCode, await DetailAsync(response)));
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException)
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
