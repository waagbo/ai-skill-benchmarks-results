using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public record Reply(ErrorDto? Error)
{
    public bool Ok => Error is null;
}

public record Reply<T>(T? Value, ErrorDto? Error) : Reply(Error);

/// <summary>Every request to the server goes through here.</summary>
public class ApiClient(HttpClient http, NavigationManager navigation)
{
    private const string SignInUrl = "api/auth/login";

    public Task<Reply<T>> GetAsync<T>(string url) => SendAsync<T>(HttpMethod.Get, url, null);

    public async Task<Reply> PostAsync(string url, object? body = null) => await SendAsync<object>(HttpMethod.Post, url, body ?? new { });

    public async Task<Reply> PutAsync(string url, object body) => await SendAsync<object>(HttpMethod.Put, url, body);

    public async Task<Reply> DeleteAsync(string url) => await SendAsync<object>(HttpMethod.Delete, url, null);

    private async Task<Reply<T>> SendAsync<T>(HttpMethod method, string url, object? body)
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
                var value = response.StatusCode == HttpStatusCode.NoContent ? default : await response.Content.ReadFromJsonAsync<T>();
                return new Reply<T>(value, null);
            }

            // The sign-in has ended: the next request shows the sign-in page.
            if (response.StatusCode == HttpStatusCode.Unauthorized && url != SignInUrl)
            {
                navigation.NavigateTo("login");
                return Failed<T>("signed_out", "You are signed out.");
            }

            return new Reply<T>(default, await ReadErrorAsync(response));
        }
        catch (HttpRequestException)
        {
            return Failed<T>("unavailable", "The server cannot be reached.");
        }
        catch (TaskCanceledException)
        {
            return Failed<T>("unavailable", "The server did not answer in time.");
        }
        catch (JsonException)
        {
            return Failed<T>("failed", "The server's answer could not be read.");
        }
    }

    private static Reply<T> Failed<T>(string code, string message) => new(default, new ErrorDto(code, message));

    private static async Task<ErrorDto> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            if (await response.Content.ReadFromJsonAsync<ErrorDto>() is { Code: not null, Message: not null } error)
            {
                return error;
            }
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            // Not one of the server's own answers, such as a page from a proxy.
        }

        return new ErrorDto("failed", "Something went wrong on the server.");
    }
}
