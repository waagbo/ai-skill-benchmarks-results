using System.Security.Claims;

namespace TaskBoard.Server.Auth;

public static class CurrentUser
{
    /// <summary>The id of the signed-in User. Only for endpoints that require sign-in, which all but one do.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
