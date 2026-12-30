using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in. The server's cookie is what counts; this mirrors it.</summary>
public sealed class SessionState : AuthenticationStateProvider
{
    private readonly ApiClient _api;
    private Task<AuthenticationState>? _state;

    public SessionState(ApiClient api)
    {
        _api = api;
        _api.SessionEnded += () =>
        {
            if (User is not null)
            {
                Set(null);
            }
        };
    }

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public async Task SignInAsync(string email, string password) =>
        Set(await _api.SendAsync<UserDto>(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password)));

    public async Task SignOutAsync()
    {
        try
        {
            await _api.SendAsync(HttpMethod.Post, "api/auth/logout");
        }
        catch (ApiException e) when (e.Status == HttpStatusCode.Unauthorized)
        {
            // Already signed out.
        }

        Set(null);
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            User = await _api.GetAsync<UserDto>("api/auth/me");
        }
        catch (ApiException)
        {
            User = null;
        }

        return ToState(User);
    }

    private void Set(UserDto? user)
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
