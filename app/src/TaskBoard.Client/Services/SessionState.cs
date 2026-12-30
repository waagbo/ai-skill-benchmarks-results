using TaskBoard.Contracts;

namespace TaskBoard.Client.Services;

public sealed class SessionState(ApiClient api)
{
    public UserDto? User { get; private set; }

    public async Task<UserDto?> LoadAsync() => User ??= (await api.GetAsync<UserDto>("api/auth/me")).Value;

    public void SignedIn(UserDto user) => User = user;
}
