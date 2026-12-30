using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

/// <summary>
/// Who is signed in, as far as the client knows. It only decides what to show;
/// the server checks every request on its own.
/// </summary>
public class Session(HttpClient http) : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private Task<AuthenticationState>? state;

    public UserDto? User { get; private set; }

    public override Task<AuthenticationState> GetAuthenticationStateAsync() => state ??= LoadAsync();

    public async Task<string?> SignInAsync(string email, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));
        if (!response.IsSuccessStatusCode)
        {
            return await ApiClient.ErrorTextAsync(response);
        }

        Set((await response.Content.ReadFromJsonAsync<UserDto>())!);
        return null;
    }

    public async Task SignOutAsync()
    {
        using var response = await http.PostAsync("api/auth/logout", null);
        // 401 means the server had already forgotten the sign-in.
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            response.EnsureSuccessStatusCode();
        }

        Set(null);
    }

    /// <summary>The server no longer accepts the sign-in cookie.</summary>
    public void Expired() => Set(null);

    private void Set(UserDto? user)
    {
        User = user;
        state = Task.FromResult(StateFor(user));
        NotifyAuthenticationStateChanged(state);
    }

    private async Task<AuthenticationState> LoadAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        User = response.IsSuccessStatusCode ? await response.Content.ReadFromJsonAsync<UserDto>() : null;
        return StateFor(User);
    }

    private static AuthenticationState StateFor(UserDto? user) => user is null
        ? Anonymous
        : new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)],
            authenticationType: "cookie")));
}
