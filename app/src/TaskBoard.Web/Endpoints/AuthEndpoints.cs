using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class AuthEndpoints
{
    // One message for every failure, so the answer does not reveal which addresses have an account.
    private const string SignInFailed =
        "Incorrect email or password. After many failed attempts, sign-in is blocked for a few minutes.";

    public static void MapAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", async (
            LoginRequest request, SignInManager<AppUser> signIn, UserManager<AppUser> users) =>
        {
            var user = await users.FindByEmailAsync(request.Email.Trim());
            if (user is null)
            {
                return Results.Problem(SignInFailed, statusCode: StatusCodes.Status401Unauthorized);
            }

            var result = await signIn.PasswordSignInAsync(
                user, request.Password, isPersistent: false, lockoutOnFailure: true);

            return result.Succeeded
                ? Results.Ok(ToDto(user))
                : Results.Problem(SignInFailed, statusCode: StatusCodes.Status401Unauthorized);
        }).AllowAnonymous();

        api.MapPost("/auth/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        api.MapGet("/auth/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
