using System.Net;
using System.Net.Http.Json;
using TaskBoard.Contracts.Auth;

namespace TaskBoard.Client.Features.Auth;

public sealed class AuthClient(HttpClient http, Session session)
{
    /// <summary>Picks up the sign-in cookie after a reload.</summary>
    public async Task RestoreAsync()
    {
        using var response = await http.GetAsync("api/auth/me");
        if (response.IsSuccessStatusCode)
        {
            session.Set(await response.Content.ReadFromJsonAsync<CurrentUser>());
        }
    }

    /// <returns>Null on success, otherwise the message to show.</returns>
    public async Task<string?> SignInAsync(string email, string password)
    {
        using var response = await http.PostAsJsonAsync("api/auth/sign-in", new SignInRequest(email, password));
        if (response.IsSuccessStatusCode)
        {
            session.Set(await response.Content.ReadFromJsonAsync<CurrentUser>());
            return null;
        }

        return response.StatusCode == HttpStatusCode.Unauthorized
            ? "Sign-in failed. Check your email and password. After several failed attempts you have to wait 5 minutes."
            : "Sign-in failed. Please try again.";
    }

    public async Task SignOutAsync()
    {
        var response = await http.PostAsync("api/auth/sign-out", null);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            // Stale token: the handler has dropped it, so the second attempt fetches a new one.
            response = await http.PostAsync("api/auth/sign-out", null);
        }

        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            response.EnsureSuccessStatusCode();
        }

        session.Set(null);
    }
}
