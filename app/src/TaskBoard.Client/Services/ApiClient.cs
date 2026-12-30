using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Services;

/// <summary>A request the server refused or never got. The message is meant for the user.</summary>
public class ApiException(string message, HttpStatusCode? status) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public class ApiClient(HttpClient http, Session session, NavigationManager navigation)
{
    public async Task<T> GetAsync<T>(string url)
    {
        using var response = await SendAsync(HttpMethod.Get, url, null);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task<T> PostAsync<T>(string url, object body)
    {
        using var response = await SendAsync(HttpMethod.Post, url, body);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task PostAsync(string url, object body) => (await SendAsync(HttpMethod.Post, url, body)).Dispose();

    public async Task PutAsync(string url, object body) => (await SendAsync(HttpMethod.Put, url, body)).Dispose();

    public async Task DeleteAsync(string url) => (await SendAsync(HttpMethod.Delete, url, null)).Dispose();

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        HttpResponseMessage response;
        try
        {
            response = await http.SendAsync(request);
        }
        catch (HttpRequestException)
        {
            throw new ApiException("The server could not be reached. Try again.", null);
        }

        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                session.Expired();
                navigation.NavigateTo("login");
                throw new ApiException("Sign in again.", response.StatusCode);
            }

            throw new ApiException(await ErrorTextAsync(response), response.StatusCode);
        }
    }

    public static async Task<string> ErrorTextAsync(HttpResponseMessage response)
    {
        const string fallback = "Something went wrong. Try again.";
        if (response.Content.Headers.ContentType?.MediaType != "application/problem+json")
        {
            return fallback;
        }

        var problem = await response.Content.ReadFromJsonAsync<Problem>();
        return problem?.Detail ?? fallback;
    }

    private sealed record Problem(string? Detail);
}
