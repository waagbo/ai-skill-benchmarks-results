using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Api;

internal static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapPost("/login", async (LoginRequest request, SignInManager<AppUser> signIn) =>
        {
            var user = await signIn.UserManager.FindByEmailAsync(request.Email?.Trim() ?? "");
            var result = user is null
                ? Microsoft.AspNetCore.Identity.SignInResult.Failed
                : await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                return ApiResults.Problem(StatusCodes.Status401Unauthorized, "Too many failed attempts. Try again in a few minutes.");
            }

            return result.Succeeded
                ? Results.Ok(ToDto(user!))
                : ApiResults.Problem(StatusCodes.Status401Unauthorized, "Wrong email or password.");
        }).AllowAnonymous();

        auth.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        auth.MapGet("/me", async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? Results.Ok(ToDto(user)) : Results.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.DisplayName, user.Color);
}
