using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as the server sees it.</summary>
public sealed class AuthState(HttpClient http) : AuthenticationStateProvider
{
    private Task<AuthenticationState>? _state;

    public CurrentUser? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => _state ??= LoadAsync();

    public async Task<bool> SignInAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return false;
        }

        response.EnsureSuccessStatusCode();
        User = await response.Content.ReadFromJsonAsync<CurrentUser>();
        _state = Task.FromResult(ToState(User));
        NotifyAuthenticationStateChanged(_state);
        return true;
    }

    public async Task SignOutAsync()
    {
        using var response = await http.PostAsync("api/auth/logout", null);

        // 401 means the session had already ended, for example in another tab.
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            response.EnsureSuccessStatusCode();
        }
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        User = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<CurrentUser>() : null;
        return ToState(User);
    }

    private static AuthenticationState ToState(CurrentUser? user)
    {
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
                authenticationType: "cookie");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
