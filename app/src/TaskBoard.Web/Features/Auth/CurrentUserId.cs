using System.Security.Claims;

namespace TaskBoard.Web.Features.Auth;

internal static class CurrentUserId
{
    /// <summary>The signed-in user. Only for endpoints that require one.</summary>
    public static Guid Id(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The request has no signed-in user."));
}
