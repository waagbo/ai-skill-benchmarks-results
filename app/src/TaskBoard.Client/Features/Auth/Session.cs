using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared.Auth;

namespace TaskBoard.Client.Features.Auth;

/// <summary>Who is signed in, as far as the browser knows. The server decides what they may do.</summary>
public class Session : AuthenticationStateProvider
{
    private Task<UserInfo?>? _user;

    /// <summary>Set once at startup, because the HttpClient reports back to this class.</summary>
    public HttpClient Http { get; set; } = null!;

    public Task<UserInfo?> GetUserAsync() => _user ??= LoadAsync();

    public override async Task<AuthenticationState> GetAuthenticationStateAsync() => ToState(await GetUserAsync());

    /// <returns>False when the email and password were not accepted.</returns>
    public async Task<bool> SignInAsync(string email, string password)
    {
        var response = await Http.PostAsJsonAsync("api/auth/sign-in", new SignInRequest(email, password));
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;

        response.EnsureSuccessStatusCode();
        Set(await response.Content.ReadFromJsonAsync<UserInfo>());
        return true;
    }

    public async Task SignOutAsync()
    {
        var response = await Http.PostAsync("api/auth/sign-out", null);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
            response.EnsureSuccessStatusCode();
        Set(null);
    }

    /// <summary>The server no longer accepts the session.</summary>
    public void Expire()
    {
        // Ignored while the User is being loaded or is already signed out, where 401 is the expected answer.
        if (_user is { IsCompletedSuccessfully: true, Result: not null })
            Set(null);
    }

    private async Task<UserInfo?> LoadAsync()
    {
        var response = await Http.GetAsync("api/auth/me");
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<UserInfo>();
    }

    private void Set(UserInfo? user)
    {
        _user = Task.FromResult(user);
        NotifyAuthenticationStateChanged(Task.FromResult(ToState(user)));
    }

    private static AuthenticationState ToState(UserInfo? user) => new(new ClaimsPrincipal(user is null
        ? new ClaimsIdentity()
        : new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Name, user.Name)], "cookie")));
}
