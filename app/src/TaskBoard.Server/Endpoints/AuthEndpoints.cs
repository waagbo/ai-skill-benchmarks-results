using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Server.Endpoints;

internal static class AuthEndpoints
{
    // The passwords for one address are checked one after another. Checked side by side, most wrong ones would
    // not count towards the block: Identity drops a count that another request has changed in the meantime.
    // Addresses share these turns by their hash, which keeps the number fixed.
    private static readonly SemaphoreSlim[] PasswordTurns =
        [.. Enumerable.Range(0, 64).Select(_ => new SemaphoreSlim(1, 1))];

    // Checked for an address that has no user, so that the answer takes as long as for a wrong password.
    private static readonly string NobodysPasswordHash =
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString());

    public static void MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");
        auth.MapPost("/login", LoginAsync).AllowAnonymous();
        auth.MapPost("/logout", LogoutAsync);
        auth.MapGet("/me", GetCurrentUserAsync);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        SignInManager<User> signIn,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var address = signIn.UserManager.NormalizeEmail(email)!;
        var turn = PasswordTurns[(uint)address.GetHashCode() % PasswordTurns.Length];

        User? user;
        var succeeded = false;
        await turn.WaitAsync(cancellationToken);
        try
        {
            // Read in this turn, so that it has the count that the turn before left.
            user = await signIn.UserManager.FindByEmailAsync(email);
            if (user is null)
            {
                signIn.UserManager.PasswordHasher.VerifyHashedPassword(null!, NobodysPasswordHash, request.Password);
            }
            else
            {
                succeeded = (await signIn.PasswordSignInAsync(
                    user, request.Password, isPersistent: false, lockoutOnFailure: true)).Succeeded;
            }
        }
        finally
        {
            turn.Release();
        }

        if (!succeeded)
        {
            // One answer for every failure, so that it does not tell which addresses have a user.
            return TypedResults.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Sign-in failed",
                detail: "Wrong email address or password. After five wrong passwords, sign-in is blocked for five minutes.");
        }

        return TypedResults.Ok(ToContract(user!));
    }

    private static async Task<IResult> LogoutAsync(SignInManager<User> signIn)
    {
        await signIn.SignOutAsync();
        return TypedResults.NoContent();
    }

    private static async Task<IResult> GetCurrentUserAsync(ClaimsPrincipal principal, UserManager<User> users)
    {
        var user = await users.GetUserAsync(principal);
        return user is null ? TypedResults.Unauthorized() : TypedResults.Ok(ToContract(user));
    }

    private static CurrentUser ToContract(User user) => new(user.Id, user.Email!, user.DisplayName);
}
