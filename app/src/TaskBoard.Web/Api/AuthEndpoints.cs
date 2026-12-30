using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        api.MapPost("/auth/login", async (LoginRequest request, SignInManager<AppUser> signIn) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email?.Trim() ?? "");
            if (user is null)
                return Results.Unauthorized();
            var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        });

        api.MapPost("/auth/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        api.MapGet("/auth/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new UserDto(user.Id, user.Email!, user.Name))
                : Results.Unauthorized()).RequireAuthorization();
    }

    public static string Id(this ClaimsPrincipal principal) => principal.FindFirstValue(ClaimTypes.NameIdentifier)!;
}
