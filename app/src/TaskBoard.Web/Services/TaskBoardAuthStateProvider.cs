using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Shared;

namespace TaskBoard.Web.Services;

/// <summary>Reads the signed-in user from the server's authentication cookie.</summary>
public sealed class TaskBoardAuthStateProvider(TaskBoardApi api) : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));
    private bool _loaded;
    private AuthUserDto? _user;

    public AuthUserDto? CurrentUser => _user;

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (!_loaded)
        {
            try
            {
                _user = await api.GetMeAsync();
            }
            catch (ApiException)
            {
                _user = null;
            }

            _loaded = true;
        }

        return ToAuthenticationState(_user);
    }

    public void SetUser(AuthUserDto? user)
    {
        _user = user;
        _loaded = true;
        NotifyAuthenticationStateChanged(Task.FromResult(ToAuthenticationState(user)));
    }

    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..1].ToUpperInvariant(),
            _ => string.Concat(parts[0][..1], parts[^1][..1]).ToUpperInvariant(),
        };
    }

    private static AuthenticationState ToAuthenticationState(AuthUserDto? user)
    {
        if (user is null)
        {
            return Anonymous;
        }

        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Name),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim("avatar", user.AvatarColor),
            new Claim("initials", user.Initials),
        ], "TaskBoard");

        return new AuthenticationState(new ClaimsPrincipal(identity));
    }
}
