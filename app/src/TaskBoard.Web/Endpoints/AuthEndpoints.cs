using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", LoginAsync).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(ToDto(user))
                : Results.Unauthorized());
    }

    public static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);

    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signInManager)
    {
        const string wrongCredentials = "Wrong email or password.";

        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Results.Problem(wrongCredentials, statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await signInManager.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            return Results.Ok(ToDto(user));
        }

        return Results.Problem(
            result.IsLockedOut ? "Too many failed attempts. Try again in a few minutes." : wrongCredentials,
            statusCode: StatusCodes.Status401Unauthorized);
    }
}
