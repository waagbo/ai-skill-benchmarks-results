using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

public class Api(HttpClient http, NavigationManager navigation)
{
    public UserDto? User { get; private set; }

    /// <summary>Whether the last change was refused because someone else had changed the same thing.</summary>
    public bool LastWasConflict { get; private set; }

    public async Task<UserDto?> LoadUserAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        return User = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
    }

    public async Task<bool> SignInAsync(string email, string password)
    {
        using var response = await SendRawAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;
        response.EnsureSuccessStatusCode();
        return await LoadUserAsync() is not null;
    }

    public async Task SignOutAsync()
    {
        using var response = await SendRawAsync(HttpMethod.Post, "api/auth/logout", null);
        // A full load drops everything the client holds about the signed-out user.
        navigation.NavigateTo("login", forceLoad: true);
    }

    /// <summary>The resource, or null when it does not exist, is not ours, or the session has ended.</summary>
    public async Task<T?> GetAsync<T>(string url) where T : class
    {
        using var response = await http.GetAsync(url);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            SessionEnded();
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>Makes a change. Returns null on success and otherwise a message to show.</summary>
    public async Task<string?> SendAsync(HttpMethod method, string url, object? body = null)
    {
        LastWasConflict = false;
        try
        {
            using var response = await SendRawAsync(method, url, body);
            LastWasConflict = response.StatusCode == HttpStatusCode.Conflict;
            if (response.IsSuccessStatusCode)
                return null;
            switch (response.StatusCode)
            {
                case HttpStatusCode.Unauthorized:
                    SessionEnded();
                    return "Your session has ended.";
                case HttpStatusCode.NotFound:
                    return "This no longer exists, or you no longer have access to it.";
                case HttpStatusCode.Forbidden:
                    return "Only the owner of the board can do that.";
                case HttpStatusCode.BadRequest or HttpStatusCode.Conflict:
                    return (await response.Content.ReadFromJsonAsync<ErrorDto>())?.Message;
                default:
                    return "Something went wrong. Please try again.";
            }
        }
        catch (HttpRequestException)
        {
            return "The server cannot be reached. Please try again.";
        }
    }

    private async Task<HttpResponseMessage> SendRawAsync(HttpMethod method, string url, object? body)
    {
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add(ApiHeaders.Csrf, "1");
        if (body is not null)
            request.Content = JsonContent.Create(body, body.GetType());
        return await http.SendAsync(request);
    }

    private void SessionEnded() => navigation.NavigateTo("login", forceLoad: true);
}
