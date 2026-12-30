using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>A request the server refused, with a message that can be shown to the user.</summary>
public class ApiException(string message, HttpStatusCode? status) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public class ApiClient(HttpClient http, NavigationManager navigation)
{
    public Task<T> GetAsync<T>(string url) => ReadAsync<T>(new(HttpMethod.Get, url));

    public Task<T> PostAsync<T>(string url, object body) =>
        ReadAsync<T>(new(HttpMethod.Post, url) { Content = JsonContent.Create(body) });

    public Task PostAsync(string url, object? body = null) => SendAsync(HttpMethod.Post, url, body);

    public Task PutAsync(string url, object body) => SendAsync(HttpMethod.Put, url, body);

    public Task DeleteAsync(string url) => SendAsync(HttpMethod.Delete, url, null);

    private async Task SendAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        using var response = await RequestAsync(request);
    }

    private async Task<T> ReadAsync<T>(HttpRequestMessage request)
    {
        using var response = await RequestAsync(request);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<HttpResponseMessage> RequestAsync(HttpRequestMessage request)
    {
        request.Headers.Add(Api.CsrfHeader, "1");
        // Read before sending: HttpClient replaces the relative address with an absolute one.
        var isAuthCall = request.RequestUri!.OriginalString.StartsWith("api/auth/");

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException("The server cannot be reached. Try again in a moment.", null);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        // A session that ran out sends the user to sign in again.
        if (response.StatusCode == HttpStatusCode.Unauthorized && !isAuthCall)
        {
            navigation.NavigateTo("login", forceLoad: true);
        }

        string? detail = null;
        if (response.Content.Headers.ContentType?.MediaType == "application/problem+json")
        {
            detail = (await response.Content.ReadFromJsonAsync<Problem>())?.Detail;
        }

        var status = response.StatusCode;
        response.Dispose();
        throw new ApiException(detail ?? "That did not work. Reload the page and try again.", status);
    }

    private record Problem(string? Detail);
}
