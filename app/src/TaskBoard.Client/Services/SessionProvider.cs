using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as told by the server. The cookie itself is not readable here.</summary>
public class SessionProvider(ApiClient api) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public async Task SignInAsync(string email, string password)
    {
        User = await api.PostAsync<UserDto>("api/auth/login", new LoginRequest(email, password));
        _state = Task.FromResult(ToState(User));
        NotifyAuthenticationStateChanged(_state);
    }

    public Task SignOutAsync() => api.PostAsync("api/auth/logout");

    private async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            User = await api.GetAsync<UserDto>("api/auth/me");
        }
        catch (ApiException e) when (e.Status == HttpStatusCode.Unauthorized)
        {
            User = null;
        }

        return ToState(User);
    }

    private static AuthenticationState ToState(UserDto? user) => new(new ClaimsPrincipal(
        user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, user.Name)], "cookie")));
}
