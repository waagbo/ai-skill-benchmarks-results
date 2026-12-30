using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts.Auth;
using TaskBoard.Server.Infrastructure;

namespace TaskBoard.Server.Features.Auth;

public sealed class AuthEndpoints : IEndpoints
{
    public void Map(IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");

        // Anonymous because signing in needs a token first.
        auth.MapGet("/antiforgery", (IAntiforgery antiforgery, HttpContext http) =>
                new AntiforgeryTokenResponse(antiforgery.GetAndStoreTokens(http).RequestToken!))
            .AllowAnonymous();

        auth.MapPost("/sign-in", SignInAsync).AllowAnonymous();

        auth.MapPost("/sign-out", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        });

        auth.MapGet("/me", async (UserManager<AppUser> users, HttpContext http) =>
            await users.GetUserAsync(http.User) is { } user
                ? Results.Ok(ToContract(user))
                : Results.Unauthorized());
    }

    private static async Task<IResult> SignInAsync(SignInRequest request, SignInManager<AppUser> signIn, UserManager<AppUser> users)
    {
        // Unknown address, wrong password and lockout give the same answer, so that it does not reveal who is a User.
        if (await users.FindByEmailAsync(request.Email ?? "") is not { } user)
        {
            return Results.Unauthorized();
        }

        var result = await signIn.PasswordSignInAsync(user, request.Password ?? "", isPersistent: true, lockoutOnFailure: true);
        return result.Succeeded ? Results.Ok(ToContract(user)) : Results.Unauthorized();
    }

    private static CurrentUser ToContract(AppUser user) => new(user.Id, user.Email!, user.Name);
}
