using System.Security.Claims;

namespace TaskBoard.Server.Features.Auth;

public static class SignedInUser
{
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
