using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public sealed class Session(Api api)
{
    public UserDto? User { get; private set; }

    public string? Error { get; private set; }

    public async Task LoadAsync()
    {
        if (User is not null)
            return;

        var fetched = await api.GetAsync<UserDto>("api/auth/me");
        (User, Error) = (fetched.Value, fetched.Error);
    }

    public void Clear() => User = null;
}
