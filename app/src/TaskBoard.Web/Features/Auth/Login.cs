using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

internal static class Login
{
    // Verified when there is no account to check, so that both cases cost the same time.
    private static readonly AppUser Nobody = new() { DisplayName = "" };
    private static string? _nobodyHash;

    // A password check is slow and holds a database connection, so only a few run at once.
    // The rest wait here without one, and a burst of guesses cannot use up the pool.
    private static readonly SemaphoreSlim Checks = new(Math.Max(2, Environment.ProcessorCount));

    // Attempts on one address queue here before asking for a slot above, so that a flood at one address
    // holds at most one of them. Addresses share queues by hash, which differs from run to run.
    private static readonly SemaphoreSlim[] Queues = [.. Enumerable.Range(0, 256).Select(_ => new SemaphoreSlim(1))];

    public static async Task<Results<Ok<UserDto>, ProblemHttpResult>> HandleAsync(
        LoginRequest request, HttpContext context,
        UserManager<AppUser> users, SignInManager<AppUser> signIn, IPasswordHasher<AppUser> hasher,
        BoardDbContext db, DatabaseTicketStore sessions, CancellationToken ct)
    {
        var email = request.Email ?? "";
        var password = request.Password ?? "";
        if (email.Length > 256 || password.Length > 1000 || email.Contains('\0') || password.Contains('\0'))
        {
            return Refused(); // no account has such credentials
        }

        AppUser? user;
        var succeeded = false;
        var normalized = users.NormalizeEmail(email);
        var queue = Queues[(uint)normalized.GetHashCode(StringComparison.Ordinal) % Queues.Length];
        await queue.WaitAsync(ct);
        try
        {
            await Checks.WaitAsync(ct);
            try
            {
                // Attempts on one address take turns, with or without an account. Otherwise guesses sent
                // together would read the same failure count, and only real accounts would be slowed down.
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({normalized}, 0))", ct);

                user = await users.FindByEmailAsync(email);
                if (user is null || await users.IsLockedOutAsync(user))
                {
                    // Nothing to check, so spend the time a check takes: every attempt costs one.
                    _nobodyHash ??= hasher.HashPassword(Nobody, "no such account");
                    hasher.VerifyHashedPassword(Nobody, _nobodyHash, password);
                }
                else
                {
                    succeeded = (await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)).Succeeded;
                }

                await transaction.CommitAsync(ct);
            }
            finally
            {
                Checks.Release();
            }
        }
        finally
        {
            queue.Release();
        }

        if (user is null || !succeeded)
        {
            return Refused();
        }

        await signIn.SignInAsync(user, isPersistent: false);
        if (context.Items[DatabaseTicketStore.PreviousSession] is string previous)
        {
            await sessions.RemoveAsync(previous);
        }

        return TypedResults.Ok(new UserDto(user.Id, user.DisplayName, user.Email!));
    }

    private static ProblemHttpResult Refused() => TypedResults.Problem(
        "Email or password is incorrect.", statusCode: StatusCodes.Status401Unauthorized);
}
