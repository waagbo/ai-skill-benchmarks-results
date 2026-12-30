using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

internal static class AuthEndpoints
{
    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/login", SignInAsync).AllowAnonymous();
        auth.MapPost("/logout", SignOutAsync);
        auth.MapGet("/me", CurrentUserAsync);
    }

    // Identity counts a failure with an optimistic write that a simultaneous attempt loses, so a burst of
    // guesses would be counted once and never lock. Attempts on one address therefore take turns. They wait
    // here, holding no database connection, and whether or not the account exists. This assumes one server
    // process, which is all V1 runs; several would need a lock they share.
    private static readonly SemaphoreSlim[] Turns = Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1)).ToArray();

    private static async Task<Results<Ok<UserDto>, ProblemHttpResult>> SignInAsync(
        LoginRequest request, UserManager<AppUser> users, SignInManager<AppUser> signIn, BoardDbContext db,
        CancellationToken ct)
    {
        var failed = TypedResults.Problem(statusCode: StatusCodes.Status401Unauthorized, title: AuthMessages.SignInFailed);
        var email = request.Email?.Trim();
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(request.Password) || !TextRules.CanBeLookedUp(email))
            return failed;

        var turn = Turns[(uint)users.NormalizeEmail(email).GetHashCode() % (uint)Turns.Length];
        await turn.WaitAsync(ct);
        try
        {
            // A request carrying an old session cookie has already had its user loaded by authentication, and a
            // query would hand back that copy, from before the other attempts. Read the account afresh.
            db.ChangeTracker.Clear();
            var user = await users.FindByEmailAsync(email);
            if (user is null || await users.IsLockedOutAsync(user))
            {
                // Check a password anyway, so that the time taken does not tell which accounts exist.
                users.PasswordHasher.VerifyHashedPassword(Nobody, NobodysHash.Value, request.Password);
                return failed;
            }

            var result = await signIn.PasswordSignInAsync(user, request.Password, isPersistent: false, lockoutOnFailure: true);
            return result.Succeeded ? TypedResults.Ok(ToDto(user)) : failed;
        }
        finally
        {
            turn.Release();
        }
    }

    private static readonly AppUser Nobody = new() { DisplayName = "" };

    private static readonly Lazy<string> NobodysHash =
        new(() => new PasswordHasher<AppUser>().HashPassword(Nobody, Guid.NewGuid().ToString()));

    private static async Task<NoContent> SignOutAsync(SignInManager<AppUser> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<UserDto>, UnauthorizedHttpResult>> CurrentUserAsync(
        ClaimsPrincipal principal, UserManager<AppUser> users) =>
        await users.GetUserAsync(principal) is { } user ? TypedResults.Ok(ToDto(user)) : TypedResults.Unauthorized();

    private static UserDto ToDto(AppUser user) => new(user.Id, user.Email!, user.DisplayName);
}
