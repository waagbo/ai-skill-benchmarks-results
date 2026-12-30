using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Api.Data;
using TaskBoard.Shared;

namespace TaskBoard.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder routes)
    {
        var auth = routes.MapGroup("/api/auth");

        auth.MapPost("/login", async (LoginRequest request, SignInManager<AppUser> signIn) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email ?? "");
            if (user is null)
            {
                return Results.Unauthorized();
            }

            var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
            return result.Succeeded ? Results.Ok(user.ToDto()) : Results.Unauthorized();
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(user.ToDto()) : Results.Unauthorized());
    }

    public static UserDto ToDto(this AppUser user) => new(user.Id, user.Name, user.Email!, user.Tone);

    public static Guid Id(this ClaimsPrincipal principal) => Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
