using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", LoginAsync).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return TypedResults.NoContent();
        });

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(user.ToDto())
                : Results.Unauthorized());
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, UserManager<AppUser> users, SignInManager<AppUser> signIn)
    {
        var user = string.IsNullOrWhiteSpace(request.Email)
            ? null
            : await users.FindByEmailAsync(request.Email.Trim());

        if (user is null || string.IsNullOrEmpty(request.Password))
        {
            return InvalidCredentials();
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return InvalidCredentials();
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return TypedResults.Ok(user.ToDto());
    }

    // The same answer for every failure, a locked account included, so it does not tell which accounts exist.
    private static IResult InvalidCredentials() => TypedResults.Problem(
        "The email or password is not correct. After many failed attempts an account is locked for a few minutes.",
        statusCode: 401);
}
