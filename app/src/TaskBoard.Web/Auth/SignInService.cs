using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

/// <summary>Checks an email address and password, and counts wrong passwords.</summary>
public class SignInService(AppDbContext db, UserManager<AppUser> users, IPasswordHasher<AppUser> hasher)
{
    private static string? _decoy;

    public async Task<AppUser?> CheckAsync(string email, string password, CancellationToken cancel)
    {
        // Long or unstorable input is refused before it costs a password hash or reaches the database.
        if (email.Length > Limits.Email || password.Length > Limits.Password || email.Contains('\0'))
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var normalized = users.NormalizeEmail(email.Trim());

        // The row lock lets guesses for one user through one at a time, so that each of them counts.
        var user = (await db.Users
            .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "NormalizedEmail" = {normalized} FOR UPDATE""")
            .ToListAsync(cancel)).SingleOrDefault();

        if (user is null || await users.IsLockedOutAsync(user))
        {
            // Spend the same time as for a wrong password, so that the answer does not tell who exists.
            SpendOneHash(password);
            return null;
        }

        var correct = await users.CheckPasswordAsync(user, password);
        var saved = correct ? await users.ResetAccessFailedCountAsync(user) : await users.AccessFailedAsync(user);
        if (!saved.Succeeded)
        {
            throw new InvalidOperationException("The sign-in attempt could not be recorded.");
        }

        await transaction.CommitAsync(cancel);
        return correct ? user : null;
    }

    private void SpendOneHash(string password)
    {
        var nobody = new AppUser { Name = "" };
        _decoy ??= hasher.HashPassword(nobody, Guid.NewGuid().ToString());
        hasher.VerifyHashedPassword(nobody, _decoy, password);
    }
}
