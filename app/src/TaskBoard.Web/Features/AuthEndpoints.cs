using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (LoginRequest request, SignInManager<AppUser> signIn) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null)
            {
                return Results.Json(new ApiError("Wrong email address or password."), statusCode: 401);
            }

            var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                return Results.Ok(ToDto(user));
            }

            var message = result.IsLockedOut
                ? "Too many failed attempts. Try again in a few minutes."
                : "Wrong email address or password.";
            return Results.Json(new ApiError(message), statusCode: 401);
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.Name);
}
