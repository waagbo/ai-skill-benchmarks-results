using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Auth;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        api.MapPost("/auth/login", Login).AllowAnonymous();
        api.MapPost("/auth/logout", Logout);
        api.MapGet("/auth/me", Me);
    }

    private static async Task<IResult> Login(
        LoginRequest request, AppDbContext db, UserManager<AppUser> users, SignInManager<AppUser> signIn,
        CancellationToken ct)
    {
        var email = request.Email.Trim();

        // Identity counts failed attempts on the user row. Attempts that run at once would overwrite
        // each other: guesses would go uncounted, and a correct password could be refused.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.LockAccountAsync(users.NormalizeEmail(email), ct);

        var user = await users.FindByEmailAsync(email);
        if (user is not null)
        {
            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            // Also after a failure, or the count of failed attempts would be lost.
            await transaction.CommitAsync(ct);
            if (result.Succeeded)
            {
                return Results.Ok(new UserDto(user.Id, user.DisplayName, user.Email!));
            }
        }

        else
        {
            // Spend the time a password check takes, so that the answer does not come faster
            // for an address that has no account.
            users.PasswordHasher.HashPassword(new AppUser { DisplayName = "" }, request.Password);
        }

        // The same answer for an unknown address, a wrong password and a locked account.
        return Results.Json(new ErrorDto("Wrong email or password."), statusCode: StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> Logout(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> Me(ClaimsPrincipal principal, UserManager<AppUser> users)
    {
        var user = await users.GetUserAsync(principal);
        return user is null
            ? Results.Unauthorized()
            : Results.Ok(new UserDto(user.Id, user.DisplayName, user.Email!));
    }
}
