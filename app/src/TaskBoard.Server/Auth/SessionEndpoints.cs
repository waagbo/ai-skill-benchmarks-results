using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Auth;

public static class SessionEndpoints
{
    public static void MapAntiforgeryToken(this IEndpointRouteBuilder app)
    {
        app.MapGet(ApiRoutes.AntiforgeryToken, (IAntiforgery antiforgery, HttpContext context) =>
            new AntiforgeryTokenResponse(antiforgery.GetAndStoreTokens(context).RequestToken!));
    }

    public static void MapSessionApi(this RouteGroupBuilder api)
    {
        api.MapPost(ApiRoutes.SignIn, SignInAsync).AllowAnonymous();

        api.MapPost(ApiRoutes.SignOut, async (SignInManager<AppUser> signIn, AppDbContext db) =>
        {
            await signIn.SignOutOfSessionAsync(db);
            return Results.NoContent();
        });

        api.MapGet(ApiRoutes.Session, async (ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user
                ? Results.Ok(new SessionInfo(user.Id, user.DisplayName, user.Email!))
                : Results.Unauthorized());
    }

    private static async Task<IResult> SignInAsync(
        SignInRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        SignInGate gate,
        AppDbContext db,
        IOptions<IdentityOptions> options,
        CancellationToken cancel)
    {
        var lockout = options.Value.Lockout;

        // One answer for a wrong password, an unknown address and a locked-out user: it tells nothing
        // about who is a user.
        var refusal = Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            detail: "The email address or the password is wrong. " +
                $"After {lockout.MaxFailedAccessAttempts} failed attempts, sign-in is locked " +
                $"for {lockout.DefaultLockoutTimeSpan.TotalMinutes:0} minutes.");

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrEmpty(request.Password))
        {
            return refusal;
        }

        using var turn = await gate.EnterAsync(users.NormalizeEmail(request.Email), cancel);
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null)
        {
            // Take as long as for a known address.
            users.PasswordHasher.HashPassword(new AppUser { DisplayName = "" }, request.Password);
            return refusal;
        }

        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            // No password was checked: take as long anyway, or the speed would show that the user exists.
            users.PasswordHasher.HashPassword(user, request.Password);
        }

        if (!result.Succeeded)
        {
            return refusal;
        }

        await signIn.SignInWithSessionAsync(db, user);
        return Results.NoContent();
    }
}
