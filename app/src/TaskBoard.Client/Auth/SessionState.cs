using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Auth;

/// <summary>
/// Who is signed in, as the client knows it. It only decides what to show: the server checks
/// every request by itself.
/// </summary>
public sealed class SessionState : AuthenticationStateProvider
{
    private readonly TaskBoardApi _api;
    private Task<AuthenticationState>? _state;

    public SessionState(TaskBoardApi api)
    {
        _api = api;
        api.SessionEnded += SignedOut;
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= Load();

    public void SignedIn(UserDto user) => Change(For(user));

    public void SignedOut() => Change(For(null));

    private async Task<AuthenticationState> Load()
    {
        try
        {
            return For(await _api.GetCurrentUser());
        }
        catch (ApiException)
        {
            return For(null);
        }
    }

    private void Change(AuthenticationState state)
    {
        _state = Task.FromResult(state);
        NotifyAuthenticationStateChanged(_state);
    }

    private static AuthenticationState For(UserDto? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
                authenticationType: "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
