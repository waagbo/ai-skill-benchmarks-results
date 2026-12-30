using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>
/// Who is signed in, as far as the browser knows. The server is what enforces it: the cookie is HttpOnly
/// and every API request is checked there.
/// </summary>
public sealed class Session(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public void SignedIn(UserDto user) => Change(user);

    public void SignedOut() => Change(null);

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

    private void Change(UserDto? user)
    {
        User = user;
        _state = Task.FromResult(ToState(user));
        NotifyAuthenticationStateChanged(_state);
    }

    private static AuthenticationState ToState(UserDto? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
                authenticationType: "cookie");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
