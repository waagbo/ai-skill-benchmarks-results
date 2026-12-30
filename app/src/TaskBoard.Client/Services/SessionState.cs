using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in. The server's cookie is what counts; this only mirrors it for the UI.</summary>
public sealed class SessionState(ApiClient api) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public async Task SignInAsync(string email, string password)
    {
        User = await api.SignInAsync(email, password);
        _state = Task.FromResult(StateFor(User));
        NotifyAuthenticationStateChanged(_state);
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            User = await api.GetCurrentUserAsync();
        }
        catch (ApiException)
        {
            // Treated as signed out; signing in will report what is wrong.
            User = null;
        }

        return StateFor(User);
    }

    private static AuthenticationState StateFor(UserDto? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Email, user.Email)], "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
