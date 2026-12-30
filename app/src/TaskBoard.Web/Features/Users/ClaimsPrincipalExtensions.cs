using System.Security.Claims;

namespace TaskBoard.Web.Features.Users;

public static class ClaimsPrincipalExtensions
{
    /// <summary>The id of the signed-in User. Only for requests that require a session.</summary>
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
