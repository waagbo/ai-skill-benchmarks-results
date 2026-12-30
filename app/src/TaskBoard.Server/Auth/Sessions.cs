using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Auth;

/// <param name="RenewAfter">How stale the end of a session may get before a request moves it forward.</param>
public sealed record SessionSettings(TimeSpan RenewAfter);

/// <summary>
/// Every sign-in gets a row, and its cookie names that row. A cookie works only while its row does,
/// so signing out ends the session for good, also for a copy of the cookie.
/// </summary>
public static class Sessions
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);

    private const string IdItem = "session";

    public static async Task SignInWithSessionAsync(this SignInManager<AppUser> signIn, AppDbContext db, AppUser user)
    {
        var now = DateTimeOffset.UtcNow;
        await db.Sessions.Where(s => s.ExpiresAt < now).ExecuteDeleteAsync();

        var session = new UserSession { UserId = user.Id, ExpiresAt = now + Lifetime };
        db.Sessions.Add(session);
        await db.SaveChangesAsync();

        var properties = new AuthenticationProperties { IsPersistent = true };
        properties.Items[IdItem] = session.Id.ToString();
        await signIn.SignInAsync(user, properties);
    }

    public static async Task SignOutOfSessionAsync(this SignInManager<AppUser> signIn, AppDbContext db)
    {
        var current = await signIn.Context.AuthenticateAsync(IdentityConstants.ApplicationScheme);
        if (IdOf(current.Properties) is { } id)
        {
            await db.Sessions.Where(s => s.Id == id).ExecuteDeleteAsync();
        }

        await signIn.SignOutAsync();
    }

    /// <summary>Runs for every request that brings a session cookie.</summary>
    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
        var id = IdOf(context.Properties);
        var userId = context.Principal!.Id();
        var renewAfter = context.HttpContext.RequestServices.GetRequiredService<SessionSettings>().RenewAfter;
        var now = DateTimeOffset.UtcNow;

        var expiresAt = await db.Sessions
            .Where(s => s.Id == id && s.UserId == userId)
            .Select(s => (DateTimeOffset?)s.ExpiresAt)
            .SingleOrDefaultAsync();
        if (expiresAt is null || expiresAt < now)
        {
            context.RejectPrincipal();
            return;
        }

        if (expiresAt < now + Lifetime - renewAfter)
        {
            await db.Sessions.Where(s => s.Id == id)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.ExpiresAt, now + Lifetime));
        }

        // Identity's own check: that the user still exists and their password is unchanged.
        await SecurityStampValidator.ValidatePrincipalAsync(context);
    }

    private static Guid? IdOf(AuthenticationProperties? properties) =>
        properties is not null && properties.Items.TryGetValue(IdItem, out var value) && Guid.TryParse(value, out var id)
            ? id
            : null;
}
