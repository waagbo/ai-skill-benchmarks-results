using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class AuthApi
{
    public static void MapAuth(this WebApplication app)
    {
        app.MapPost("/api/auth/login", async (LoginRequest request, UserManager<AppUser> users,
            SignInManager<AppUser> signIn) =>
        {
            var user = await users.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null ||
                !(await signIn.PasswordSignInAsync(user, request.Password ?? "", false, false)).Succeeded)
                return Problems.Of(401, "The email address or the password is wrong.");
            return Results.Ok(new UserDto(user.Id, user.Name, user.Email!));
        }).AllowAnonymous();

        app.MapPost("/api/auth/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        app.MapGet("/api/auth/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new UserDto(user.Id, user.Name, user.Email!))
                : Problems.Of(401, "Sign in first."));
    }
}
