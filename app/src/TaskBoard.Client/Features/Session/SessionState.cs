using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Client.Api;
using TaskBoard.Contracts;

namespace TaskBoard.Client.Features.Session;

/// <summary>Who is signed in, as the server says. The client holds no token; the session is an HttpOnly cookie.</summary>
public sealed class SessionState(HttpClient http, NavigationManager navigation) : AuthenticationStateProvider
{
    private Task<CurrentUser?>? current;

    public Task<CurrentUser?> GetUserAsync() => current ??= LoadAsync();

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var user = await GetUserAsync();
        var identity = user is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, user.Id.ToString()), new(ClaimTypes.Name, user.Name), new(ClaimTypes.Email, user.Email)],
                "session");
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public async Task SignInAsync(string email, string password)
    {
        var user = await http.PostAsJsonAsync("api/session/sign-in", new SignInRequest(email, password)).ReadAsync<CurrentUser>();
        current = Task.FromResult<CurrentUser?>(user);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task SignOutAsync()
    {
        using var response = await http.PostAsync("api/session/sign-out", null);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            await response.EnsureSucceededAsync();
        }

        // A full reload drops everything the client holds about the User.
        navigation.NavigateTo("login", forceLoad: true);
    }

    private async Task<CurrentUser?> LoadAsync()
    {
        using var response = await http.GetAsync("api/session");
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        await response.EnsureSucceededAsync();
        return await response.Content.ReadFromJsonAsync<CurrentUser>();
    }
}
