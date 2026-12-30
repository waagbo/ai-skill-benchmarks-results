using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using TaskBoard.Shared.Contracts;

namespace TaskBoard.Client.Services;

public sealed class AuthState(HttpClient http, NavigationManager navigation)
{
    public UserDto? User { get; private set; }
    public bool Initialized { get; private set; }
    public bool IsAuthenticated => User is not null;
    public string? InitializationError { get; private set; }
    public event Action? Changed;

    public async Task InitializeAsync()
    {
        if (Initialized)
        {
            return;
        }

        try
        {
            using var response = await http.GetAsync("api/auth/me");
            if (response.IsSuccessStatusCode)
            {
                User = await response.Content.ReadFromJsonAsync<UserDto>();
            }
            else if (response.StatusCode != HttpStatusCode.Unauthorized)
            {
                InitializationError = "The server did not answer. Reload the page to try again.";
            }
        }
        catch (HttpRequestException)
        {
            InitializationError = "The server did not answer. Reload the page to try again.";
        }

        Initialized = true;
        NotifyChanged();
    }

    public async Task LoginAsync(string email, string password)
    {
        using var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        await ApiError.ThrowIfFailure(response);
        User = await response.Content.ReadFromJsonAsync<UserDto>();
        Initialized = true;
        InitializationError = null;
        NotifyChanged();
    }

    public async Task LogoutAsync()
    {
        try
        {
            using var response = await http.PostAsync("api/auth/logout", null);
            await ApiError.ThrowIfFailure(response);
        }
        finally
        {
            User = null;
            NotifyChanged();
            navigation.NavigateTo("/login");
        }
    }

    public void HandleUnauthorized()
    {
        User = null;
        Initialized = true;
        NotifyChanged();
        navigation.NavigateTo("/login");
    }

    private void NotifyChanged() => Changed?.Invoke();
}
