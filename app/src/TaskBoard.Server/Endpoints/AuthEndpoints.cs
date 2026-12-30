using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (LoginRequest request, SignInManager<User> signIn, ILogger<User> log) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email ?? "");
            var succeeded = user is not null
                && (await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: false, lockoutOnFailure: true)).Succeeded;
            if (!succeeded)
            {
                log.LogWarning("Sign-in failed for user {UserId}", user?.Id);
                // The same answer for every reason, so that it does not tell which users exist.
                return Results.Problem("The email address or password is wrong.", statusCode: StatusCodes.Status401Unauthorized);
            }

            return Results.Ok(new PersonDto(user!.Id, user.DisplayName, user.Email!));
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<User> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/me", async (HttpContext context, UserManager<User> users) =>
            await users.GetUserAsync(context.User) is { } user
                ? Results.Ok(new PersonDto(user.Id, user.DisplayName, user.Email!))
                : Results.Unauthorized());
    }
}
