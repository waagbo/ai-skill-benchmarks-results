using System.Security.Claims;

namespace TaskBoard.Server.Api;

public static class Principals
{
    /// <summary>The id of the signed-in user. Only for requests that authorization has let through.</summary>
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
