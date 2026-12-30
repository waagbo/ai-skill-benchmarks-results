using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as the server last said.</summary>
public class Session(ApiClient api)
{
    public PersonDto? User { get; private set; }

    public event Action? Changed;

    /// <summary>Asks the server. Returns a message when it could not answer.</summary>
    public async Task<string?> LoadAsync()
    {
        var me = await api.GetAsync<PersonDto>("api/auth/me");
        Set(me.Value);
        return me.Ok || me.Status == HttpStatusCode.Unauthorized ? null : me.Error;
    }

    public async Task<string?> SignInAsync(string email, string password)
    {
        var result = await api.PostAsync<PersonDto>("api/auth/login", new LoginRequest(email, password));
        if (result.Ok)
        {
            Set(result.Value);
        }

        return result.Error;
    }

    public async Task<string?> SignOutAsync()
    {
        var result = await api.PostAsync("api/auth/logout");
        if (result.Ok)
        {
            Set(null);
        }

        return result.Error;
    }

    private void Set(PersonDto? user)
    {
        User = user;
        Changed?.Invoke();
    }
}
