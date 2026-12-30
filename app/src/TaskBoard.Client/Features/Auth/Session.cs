using TaskBoard.Contracts.Auth;

namespace TaskBoard.Client.Features.Auth;

/// <summary>Who is signed in.</summary>
public sealed class Session
{
    public CurrentUser? User { get; private set; }

    public event Action? Changed;

    public void Set(CurrentUser? user)
    {
        if (User != user)
        {
            User = user;
            Changed?.Invoke();
        }
    }
}
