using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Client.Api;

/// <summary>
/// The only way the client talks to the API. Writes carry an anti-forgery token, and an ended session
/// sends the User back to the sign-in page.
/// </summary>
public sealed class ApiClient(HttpClient http, NavigationManager navigation)
{
    /// <summary>The resource, or null if it does not exist (or the User may not see it).</summary>
    public async Task<T?> FindAsync<T>(string url)
        where T : class
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        CheckSession(response);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    public async Task<T> GetAsync<T>(string url)
        where T : class =>
        await FindAsync<T>(url) ?? throw new HttpRequestException($"{url} was not found.");

    /// <summary>A write. The caller decides what a refusal means.</summary>
    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null)
    {
        // Fetched each time: a token is only valid for the User it was issued to.
        var token = await GetAsync<AntiforgeryToken>("api/auth/antiforgery");
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add(AntiforgeryToken.HeaderName, token.Token);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var response = await http.SendAsync(request);
        if (url != "api/auth/login")
        {
            CheckSession(response);
        }

        return response;
    }

    /// <summary>
    /// Throws unless the write was done, or was not found: then what it was about has already gone, which
    /// reading again shows.
    /// </summary>
    public static void EnsureSuccessOrNotFound(HttpResponseMessage response)
    {
        if (response.StatusCode != HttpStatusCode.NotFound)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private void CheckSession(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            navigation.NavigateTo("login", forceLoad: true);
        }
    }
}
