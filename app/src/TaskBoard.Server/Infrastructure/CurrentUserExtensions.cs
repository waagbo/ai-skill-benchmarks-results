using System.Security.Claims;

namespace TaskBoard.Server.Infrastructure;

public static class CurrentUserExtensions
{
    /// <summary>The id of the signed-in User. Endpoints under <c>/api</c> can rely on there being one.</summary>
    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
