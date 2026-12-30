using System.Security.Claims;

namespace TaskBoard.Server;

internal static class CurrentUserExtensions
{
    /// <summary>The ID of the signed-in user. Only for endpoints that require authorization.</summary>
    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
