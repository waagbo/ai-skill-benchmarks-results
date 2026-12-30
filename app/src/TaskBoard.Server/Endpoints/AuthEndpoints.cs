using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (LoginRequest request, SignInManager<AppUser> signIn) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email ?? "");
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            return result.Succeeded
                ? Results.Ok(new UserDto(user.Id, user.Email!, user.DisplayName))
                : Results.Unauthorized();
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new UserDto(user.Id, user.Email!, user.DisplayName))
                : Results.Unauthorized());
    }
}
