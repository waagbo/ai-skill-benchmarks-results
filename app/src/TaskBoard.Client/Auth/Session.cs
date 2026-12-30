using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Client.Auth;

/// <summary>Who is signed in, as far as the browser knows. The server decides what they may do.</summary>
public sealed class Session(HttpClient http)
{
    private bool _loaded;

    public UserDto? User { get; private set; }

    /// <summary>
    /// Asks the server who is signed in. False if it could not say, which is not the same as nobody: the
    /// session may well still be valid.
    /// </summary>
    public async Task<bool> LoadAsync(CancellationToken ct = default)
    {
        if (_loaded)
            return true;

        try
        {
            using var response = await http.GetAsync("api/auth/me", ct);
            if (response.IsSuccessStatusCode)
                User = await response.Content.ReadFromJsonAsync<UserDto>(ct);
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
                User = null;
            else
                return false;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }

        _loaded = true;
        return true;
    }

    /// <summary>Null on success, otherwise why not, in words for the person.</summary>
    public async Task<string?> SignInAsync(string email, string password, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                return AuthMessages.SignInFailed;
            if (!response.IsSuccessStatusCode)
                return "Signing in did not work because of a problem on the server. Try again.";

            User = await response.Content.ReadFromJsonAsync<UserDto>(ct);
            _loaded = true;
            return null;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return "Could not reach the server. Check your connection and try again.";
        }
    }

    /// <summary>
    /// False if the server did not confirm it. The person is then still signed in, and must not be told otherwise.
    /// </summary>
    public async Task<bool> SignOutAsync(CancellationToken ct = default)
    {
        try
        {
            using var response = await http.PostAsync("api/auth/logout", null, ct);
            if (!response.IsSuccessStatusCode && response.StatusCode != HttpStatusCode.Unauthorized)
                return false;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            return false;
        }

        Forget();
        return true;
    }

    public void Forget()
    {
        User = null;
        _loaded = true;
    }
}
