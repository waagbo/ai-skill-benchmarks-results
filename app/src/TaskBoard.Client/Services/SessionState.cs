using TaskBoard.Shared.Api;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, as far as the server has said.</summary>
public sealed class SessionState
{
    private readonly ApiClient _api;

    public SessionState(ApiClient api)
    {
        _api = api;
        api.SignedOut += () => Set(user: null);
    }

    public event Action? Changed;

    /// <summary>False until the server has said who this is, or that it is nobody.</summary>
    public bool IsKnown { get; private set; }

    /// <summary>The last question got no answer.</summary>
    public bool Failed { get; private set; }

    public SessionInfo? User { get; private set; }

    /// <summary>Asks the server. A failure keeps what was known, so a screen does not vanish.</summary>
    public async Task RefreshAsync()
    {
        Failed = false;
        Changed?.Invoke();

        var result = await _api.GetAsync<SessionInfo>(ApiRoutes.Session);
        if (result.IsOk)
        {
            Set(result.Value);
        }
        else if (result.Status != ApiStatus.SignedOut)
        {
            Failed = true;
            Changed?.Invoke();
        }
    }

    /// <summary>The server took the sign-out: nobody is signed in, whether or not it can be asked again.</summary>
    public void Clear()
    {
        Failed = false;
        Set(user: null);
    }

    private void Set(SessionInfo? user)
    {
        User = user;
        IsKnown = true;
        Changed?.Invoke();
    }
}
