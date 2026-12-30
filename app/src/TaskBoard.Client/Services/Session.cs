using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in. The server's cookie is what counts; this only drives what the screens show.</summary>
public class Session(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public void Set(UserDto? user)
    {
        User = user;
        _state = Task.FromResult(State(user));
        NotifyAuthenticationStateChanged(_state);
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/auth/me");
            User = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            User = null;
        }

        return State(User);
    }

    private static AuthenticationState State(UserDto? user) => new(new ClaimsPrincipal(
        user is null ? new ClaimsIdentity() : new ClaimsIdentity([new Claim(ClaimTypes.Name, user.Name)], "cookie")));
}
