using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Contracts;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Client.Features.Auth;

/// <summary>
/// Asks the server who is signed in; the client holds no token. Signing in and out reload the page,
/// so one answer lasts as long as this instance.
/// </summary>
public sealed class SessionStateProvider(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    private async Task<AuthenticationState> LoadAsync()
    {
        using var response = await http.GetAsync(ApiRoutes.CurrentUser);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
        }

        response.EnsureSuccessStatusCode();
        var user = (await response.Content.ReadFromJsonAsync<CurrentUser>())!;
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.DisplayName),
                new Claim(ClaimTypes.Email, user.Email),
            ],
            authenticationType: "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
