using System.Net;
using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in.</summary>
public sealed class Session(Api api)
{
    public UserDto? User { get; private set; }

    /// <summary>True once the server has said who is signed in, or that nobody is.</summary>
    public bool Known { get; private set; }

    public event Action? Changed;

    public async Task<Failure?> Load()
    {
        var result = await api.Get<UserDto>("api/session");
        if (!result.Ok && result.Failure!.Status != HttpStatusCode.Unauthorized)
        {
            return result.Failure;
        }

        Set(result.Value);
        return null;
    }

    public async Task<Failure?> SignIn(string email, string password)
    {
        api.ForgetToken();
        var result = await api.Post<UserDto>("api/session", new SignInRequest(email, password));
        if (result.Ok)
        {
            api.ForgetToken();
            Set(result.Value);
        }

        return result.Failure;
    }

    public async Task<Failure?> SignOut()
    {
        var result = await api.Delete("api/session");
        if (result.Ok)
        {
            End();
        }

        return result.Failure;
    }

    public void End()
    {
        api.ForgetToken();
        Set(null);
    }

    private void Set(UserDto? user)
    {
        User = user;
        Known = true;
        Changed?.Invoke();
    }
}
