using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Web.Services;

/// <summary>Who is signed in, as far as the client knows. The server decides what anyone may do.</summary>
public class SessionState(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public void Set(UserDto? user)
    {
        User = user;
        _state = Task.FromResult(ToState(user));
        NotifyAuthenticationStateChanged(_state);
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            response.EnsureSuccessStatusCode();
            User = await response.Content.ReadFromJsonAsync<UserDto>();
        }
        return ToState(User);
    }

    private static AuthenticationState ToState(UserDto? user) => new(new ClaimsPrincipal(user is null
        ? new ClaimsIdentity()
        : new ClaimsIdentity([new Claim(ClaimTypes.Name, user.Name)], "cookie")));
}
