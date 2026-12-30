using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as told by the server. The cookie itself is not readable here.</summary>
public sealed class AuthState(ApiClient api) : AuthenticationStateProvider
{
    private Task<UserDto?>? _user;

    public Task<UserDto?> GetUserAsync() => _user ??= api.GetCurrentUserAsync();

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        UserDto? user = null;
        try
        {
            user = await GetUserAsync();
        }
        catch (ApiException)
        {
            // Treat as signed out, and ask again next time.
            _user = null;
        }

        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
                authenticationType: "cookie");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public void SignedIn(UserDto user)
    {
        _user = Task.FromResult<UserDto?>(user);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }
}
