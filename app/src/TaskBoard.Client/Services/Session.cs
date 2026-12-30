using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>
/// Who is signed in. The cookie that proves it is HttpOnly, so the server is asked once at start-up.
/// This only steers what the client shows; the server checks every request itself.
/// </summary>
public sealed class Session(HttpClient http) : AuthenticationStateProvider
{
    private Task<UserDto?>? _current;

    public UserDto? User { get; private set; }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        User = await (_current ??= FetchUserAsync());

        var identity = User is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, User.Id.ToString()), new Claim(ClaimTypes.Name, User.DisplayName)],
                authenticationType: "cookie");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    /// <returns><c>null</c> on success, otherwise a message for the user.</returns>
    public async Task<string?> SignInAsync(string email, string password)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));
            if (!response.IsSuccessStatusCode)
            {
                return await ApiClient.ReadErrorAsync(response);
            }

            Set(await response.Content.ReadFromJsonAsync<UserDto>());
            return null;
        }
        catch (HttpRequestException)
        {
            return ApiClient.Unreachable;
        }
    }

    public async Task SignOutAsync()
    {
        try
        {
            using var response = await http.PostAsync("api/auth/logout", content: null);
        }
        finally
        {
            Set(null);
        }
    }

    /// <summary>Called when the server no longer accepts the cookie.</summary>
    public void Expire()
    {
        if (User is not null)
        {
            Set(null);
        }
    }

    private void Set(UserDto? user)
    {
        User = user;
        _current = Task.FromResult(user);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private async Task<UserDto?> FetchUserAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/auth/me");
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }
}
