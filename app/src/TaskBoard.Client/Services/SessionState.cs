using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as far as the client knows. The server decides what that person may do.</summary>
public sealed class SessionState(HttpClient http) : AuthenticationStateProvider
{
    private Task<UserDto?>? _user;

    public UserDto? User { get; private set; }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        User = await (_user ??= LoadAsync());
        var identity = User is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, User.DisplayName)], authenticationType: "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public void SignedIn(UserDto user) => Set(user);

    public void SignedOut() => Set(null);

    private void Set(UserDto? user)
    {
        User = user;
        _user = Task.FromResult(user);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private async Task<UserDto?> LoadAsync()
    {
        try
        {
            using var response = await http.GetAsync("api/auth/me");
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }
}
