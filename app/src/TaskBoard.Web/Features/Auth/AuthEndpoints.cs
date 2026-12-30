using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

internal static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/login", LoginAsync).AllowAnonymous();
        auth.MapPost("/logout", LogoutAsync);
        auth.MapGet("/me", MeAsync);
    }

    private static async Task<Results<Ok<CurrentUser>, UnauthorizedHttpResult>> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        IPasswordHasher<AppUser> passwords,
        BoardDbContext db,
        CancellationToken cancellationToken)
    {
        // 256 is the width of Identity's email column.
        if (TextRules.Clean(request.Email, 256) is not { } typed)
        {
            return TypedResults.Unauthorized();
        }

        var email = users.NormalizeEmail(typed);

        // The row stays locked until commit, so attempts on one account are checked and counted
        // one at a time. Without this, guesses sent in parallel get past the lockout.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var user = (await db.Users
                .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "NormalizedEmail" = {email} FOR UPDATE""")
                .ToListAsync(cancellationToken))
            .SingleOrDefault();
        // A locked account is refused without a look at the password, as an unknown one is.
        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Let go of the row first: what follows is slow, and other attempts may be waiting for it.
            await transaction.RollbackAsync(cancellationToken);
            // Take as long as checking a password does, so the time does not show which accounts exist.
            passwords.HashPassword(new AppUser(), request.Password);
            return TypedResults.Unauthorized();
        }

        var result = await signIn.PasswordSignInAsync(
            user, request.Password, isPersistent: false, lockoutOnFailure: true);
        await transaction.CommitAsync(cancellationToken);

        return result.Succeeded
            ? TypedResults.Ok(ToCurrentUser(user))
            : TypedResults.Unauthorized();
    }

    private static async Task<NoContent> LogoutAsync(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<CurrentUser>, UnauthorizedHttpResult>> MeAsync(
        ClaimsPrincipal principal, UserManager<AppUser> users)
    {
        var user = await users.GetUserAsync(principal);
        return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(ToCurrentUser(user));
    }

    private static CurrentUser ToCurrentUser(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
