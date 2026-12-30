using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared.Auth;

namespace TaskBoard.Server.Features.Auth;

public static class AuthEndpoints
{
    // Verified against when the email is unknown, so that the answer takes about as long as for a known one.
    private static readonly string UnknownUserHash = new PasswordHasher<AppUser>().HashPassword(null!, Guid.NewGuid().ToString());

    public static void MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var auth = routes.MapGroup("/api/auth");
        auth.MapPost("/sign-in", SignIn).AllowAnonymous();
        auth.MapPost("/sign-out", SignOut);
        auth.MapGet("/me", Me);
    }

    private static async Task<IResult> SignIn(
        SignInRequest request, SignInManager<AppUser> signIn, IPasswordHasher<AppUser> hasher)
    {
        var user = await signIn.UserManager.FindByEmailAsync(request.Email ?? "");
        if (user is null)
        {
            hasher.VerifyHashedPassword(null!, UnknownUserHash, request.Password ?? "");
            return Results.Unauthorized();
        }

        var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? Results.Ok(ToInfo(user)) : Results.Unauthorized();
    }

    private static async Task<IResult> SignOut(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Me(ClaimsPrincipal principal, UserManager<AppUser> users) =>
        await users.GetUserAsync(principal) is { } user ? Results.Ok(ToInfo(user)) : Results.Unauthorized();

    private static UserInfo ToInfo(AppUser user) => new(user.Id, user.Email!, user.Name);
}
