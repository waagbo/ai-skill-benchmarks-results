using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TaskBoard.Web.Api;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        api.MapPost("/auth/login", SignInAsync).AllowAnonymous();
        api.MapPost("/auth/logout", async (HttpContext http, SessionStore sessions) =>
        {
            await sessions.EndAsync(Guid.Parse(http.User.FindFirstValue(AuthSetup.SessionClaim)!));
            await http.SignOutAsync(AuthSetup.Scheme);
            return Results.NoContent();
        });
        api.MapGet("/auth/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
        {
            var user = await users.FindByIdAsync(principal.UserId().ToString());
            return user is null ? Results.Unauthorized() : Results.Ok(ToDto(user));
        });
    }

    public static Guid UserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task<IResult> SignInAsync(LoginRequest request, HttpContext http, SignInService signIn, SessionStore sessions, IOptions<IdentityOptions> options)
    {
        var user = await signIn.CheckAsync(request.Email, request.Password, http.RequestAborted);
        if (user is null)
        {
            var lockout = options.Value.Lockout;
            return Refusals.Refuse(StatusCodes.Status401Unauthorized, "sign_in_failed", string.Create(CultureInfo.InvariantCulture,
                $"Sign-in failed. Check your email address and password. {lockout.MaxFailedAccessAttempts} wrong passwords lock sign-in for {lockout.DefaultLockoutTimeSpan.TotalMinutes:0.##} minutes."));
        }

        var identity = new ClaimsIdentity(AuthSetup.Scheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
        identity.AddClaim(new Claim(AuthSetup.SessionClaim, (await sessions.StartAsync(user.Id)).ToString()));
        await http.SignInAsync(AuthSetup.Scheme, new ClaimsPrincipal(identity));
        return Results.Ok(ToDto(user));
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Name, user.Email!);
}
