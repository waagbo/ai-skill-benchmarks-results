using System.Security.Claims;

namespace TaskBoard.Server.Auth;

public static class ClaimsExtensions
{
    /// <summary>The signed-in user's id.</summary>
    public static Guid Id(this ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
