using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (LoginRequest request, UserManager<AppUser> users,
            SignInManager<AppUser> signIn, ILoggerFactory loggers) =>
        {
            var logger = loggers.CreateLogger("TaskBoard.Web.SignIn");
            var user = await users.FindByEmailAsync(request.Email.Trim());
            var result = user is null
                ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                : await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                // The same answer for a wrong email, a wrong password and a locked account.
                logger.LogWarning("Sign-in failed for user {UserId}, locked: {Locked}", user?.Id, result.IsLockedOut);
                return Results.Problem(
                    "Sign-in failed. Check your email and password. After many failed attempts, wait a few minutes.",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            logger.LogInformation("User {UserId} signed in", user!.Id);
            return Results.Ok(ToDto(user));
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
