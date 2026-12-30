using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as told by the server. The cookie itself is not readable here.</summary>
public class Session(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    /// <returns>An error message, or null when signed in.</returns>
    public async Task<string?> SignInAsync(string email, string password)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));
            if (!response.IsSuccessStatusCode)
                return await ApiError.ReadAsync(response);
        }
        catch (HttpRequestException)
        {
            return BoardApi.Unreachable;
        }

        Reload();
        return null;
    }

    /// <returns>False when the server could not be told, so the user is still signed in.</returns>
    public async Task<bool> SignOutAsync()
    {
        try
        {
            using var response = await http.PostAsync("api/auth/logout", null);
            if (!response.IsSuccessStatusCode)
                return false;
        }
        catch (HttpRequestException)
        {
            return false;
        }

        Reload();
        return true;
    }

    private void Reload() => NotifyAuthenticationStateChanged(_state = LoadAsync());

    private async Task<AuthenticationState> LoadAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        User = response.StatusCode == HttpStatusCode.Unauthorized
            ? null
            : await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<UserDto>();

        var identity = User is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, User.Name)], "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
