using System.Security.Claims;

using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

public static class AuthEndpoints
{
    private const string WrongCredentials = "Wrong email or password.";

    public static void MapAuthEndpoints(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/sign-in", SignInAsync).AllowAnonymous();
        auth.MapPost("/sign-out", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return TypedResults.NoContent();
        });
        auth.MapGet("/me", async Task<Results<Ok<UserDto>, UnauthorizedHttpResult>> (
            ClaimsPrincipal principal, UserManager<AppUser> users) =>
            await users.GetUserAsync(principal) is { } user ? TypedResults.Ok(ToDto(user)) : TypedResults.Unauthorized());
    }

    private static UserDto ToDto(AppUser user) => new(user.Id, user.DisplayName, user.Email!);

    private static async Task<Results<Ok<UserDto>, ProblemHttpResult>> SignInAsync(
        SignInRequest request,
        HttpContext http,
        SignInManager<AppUser> signIn,
        FailedSignInLimiter limiter,
        DatabaseTicketStore sessions,
        AppDbContext db,
        CancellationToken ct)
    {
        var address = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        if (!limiter.TryStart(address, out var attempt))
        {
            return TypedResults.Problem(
                "Too many failed attempts. Try again in a few minutes.", statusCode: StatusCodes.Status429TooManyRequests);
        }

        var email = signIn.UserManager.NormalizeEmail(request.Email ?? "");
        var password = request.Password ?? "";
        if (email.Length > 256 || password.Length > 256 || !TextRules.IsStorable(email))
        {
            return Refused();
        }

        // Locking the user row makes parallel guesses take turns, so that each failure is counted.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = await db.Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "NormalizedEmail" = {email} FOR UPDATE""")
            .SingleOrDefaultAsync(ct);

        if (user is null || await signIn.UserManager.IsLockedOutAsync(user))
        {
            // Do the same hashing work as for a real account, so that timing does not tell them apart.
            signIn.UserManager.PasswordHasher.HashPassword(new AppUser { DisplayName = "" }, password);
            return Refused();
        }

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (result.Succeeded)
        {
            await signIn.SignInAsync(user, isPersistent: false);
        }

        await transaction.CommitAsync(ct);
        if (!result.Succeeded)
        {
            return Refused();
        }

        limiter.Succeeded(address, attempt);
        await http.EndPresentedSessionAsync(sessions);
        return TypedResults.Ok(ToDto(user));

        static ProblemHttpResult Refused() =>
            TypedResults.Problem(WrongCredentials, statusCode: StatusCodes.Status401Unauthorized);
    }
}
