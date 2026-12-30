using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in. The server's cookie is the authority; this only mirrors it.</summary>
public sealed class Session(HttpClient http) : AuthenticationStateProvider
{
    private Task<UserDto?>? _user;

    public Task<UserDto?> GetUserAsync() => _user ??= LoadAsync();

    public override async Task<AuthenticationState> GetAuthenticationStateAsync() => ToState(await GetUserAsync());

    public void Set(UserDto? user)
    {
        _user = Task.FromResult(user);
        NotifyAuthenticationStateChanged(Task.FromResult(ToState(user)));
    }

    private async Task<UserDto?> LoadAsync()
    {
        try
        {
            var response = await http.GetAsync("api/auth/me");
            return response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    private static AuthenticationState ToState(UserDto? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.DisplayName)],
                "cookie");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
