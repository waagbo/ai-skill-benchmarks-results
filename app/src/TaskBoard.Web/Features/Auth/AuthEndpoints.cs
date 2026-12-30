using TaskBoard.Web.Security;

namespace TaskBoard.Web.Features.Auth;

internal static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", Login.HandleAsync).AllowAnonymous().WithMetadata(new StartsNewSession())
            .RequireRateLimiting(SecuritySetup.SignInLimit);
        api.MapPost("/auth/logout", Logout.HandleAsync);
        api.MapGet("/auth/me", Me.HandleAsync);
    }
}
