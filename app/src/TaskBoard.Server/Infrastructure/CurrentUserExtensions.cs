using System.Security.Claims;

namespace TaskBoard.Server.Infrastructure;

public static class CurrentUserExtensions
{
    /// <summary>The signed-in user's id. Only for endpoints that require sign-in.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
