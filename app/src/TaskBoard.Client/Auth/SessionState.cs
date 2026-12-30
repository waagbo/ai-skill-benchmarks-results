using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Client.Api;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Auth;

/// <summary>Who is signed in. The server's cookie is the credential: nothing is kept in browser storage.</summary>
public sealed class SessionState(ApiClient api, LiveConnection live) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? state;

    /// <summary>The signed-in User. Set on every page that requires sign-in.</summary>
    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => state ??= LoadAsync();

    /// <summary>False when sign-in is refused.</summary>
    public async Task<bool> SignInAsync(string email, string password)
    {
        if (await api.SignInAsync(new SignInRequest(email, password)) is not { } user)
            return false;

        state = Task.FromResult(StateFor(user));
        NotifyAuthenticationStateChanged(state);
        return true;
    }

    private async Task<AuthenticationState> LoadAsync() => StateFor(await api.GetCurrentUserAsync());

    private AuthenticationState StateFor(UserDto? user)
    {
        User = user;
        if (user is not null)
            live.Start();
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
                authenticationType: "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
