using TaskBoard.Shared;

namespace TaskBoard.Client.Api;

/// <summary>Who is signed in, as far as the client knows. The server decides.</summary>
public sealed class SessionState
{
    public UserDto? User { get; set; }

    /// <summary>The server said the session is over.</summary>
    public event Action? Ended;

    public void End()
    {
        User = null;
        Ended?.Invoke();
    }
}
