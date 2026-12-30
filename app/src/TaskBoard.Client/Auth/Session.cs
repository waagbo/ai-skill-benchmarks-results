using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Client.Api;
using TaskBoard.Shared;

namespace TaskBoard.Client.Auth;

/// <summary>
/// Who is signed in. The cookie that proves it belongs to the browser, so the client asks the server. This
/// only decides what the client shows: the server checks every request itself.
/// </summary>
public sealed class Session(ApiClient api) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public CurrentUser? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public async Task SignInAsync(string email, string password)
    {
        User = await api.SignInAsync(email, password);
        _state = Task.FromResult(ToState(User));
        NotifyAuthenticationStateChanged(_state);
    }

    /// <summary>Ends the session on the server. The caller then loads the sign-in page anew.</summary>
    public Task SignOutAsync() => api.SignOutAsync();

    private async Task<AuthenticationState> LoadAsync()
    {
        try
        {
            User = await api.GetCurrentUserAsync();
        }
        catch (ApiException)
        {
            // Without an answer, nobody counts as signed in. The sign-in page then tells why.
            User = null;
        }

        return ToState(User);
    }

    private static AuthenticationState ToState(CurrentUser? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.DisplayName)],
                authenticationType: "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
