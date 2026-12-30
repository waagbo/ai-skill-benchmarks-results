using TaskBoard.Shared;

namespace TaskBoard.Client.Services;

/// <summary>Who is signed in, for the top bar. The server decides what they may do.</summary>
public class CurrentUser(ApiClient api)
{
    public UserDto? User { get; private set; }

    public event Action? Changed;

    public async Task<Reply<UserDto>> LoadAsync()
    {
        var reply = await api.GetAsync<UserDto>("api/auth/me");
        Set(reply.Value);
        return reply;
    }

    public void Set(UserDto? user)
    {
        User = user;
        Changed?.Invoke();
    }
}
