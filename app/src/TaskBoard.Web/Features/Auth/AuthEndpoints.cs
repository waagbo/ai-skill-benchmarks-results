using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts.Auth;
using TaskBoard.Web.Data.Entities;
using TaskBoard.Web.Infrastructure;

namespace TaskBoard.Web.Features.Auth;

internal sealed class AuthEndpoints : IEndpointModule
{
    public void Map(ApiRoutes routes)
    {
        routes.Public.MapGet("/auth/antiforgery", (IAntiforgery antiforgery, HttpContext context) =>
            new AntiforgeryToken(antiforgery.GetAndStoreTokens(context).RequestToken!));
        routes.Public.MapPost("/auth/login", SignIn);
        routes.Api.MapGet("/auth/me", Me);
        routes.Api.MapPost("/auth/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });
    }

    // Every failure is the same bare 401, so it reveals neither whether the email exists nor a lockout.
    private static async Task<IResult> SignIn(LoginRequest request, SignInManager<AppUser> signIn)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var user = await signIn.UserManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
        return result.Succeeded ? Results.Ok() : Results.StatusCode(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> Me(HttpContext context, UserManager<AppUser> users)
    {
        var user = await users.GetUserAsync(context.User);
        return user is null
            ? Results.StatusCode(StatusCodes.Status401Unauthorized)
            : Results.Ok(new CurrentUser(user.Id, user.Email!, user.DisplayName));
    }
}
