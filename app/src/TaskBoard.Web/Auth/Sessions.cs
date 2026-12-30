using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public sealed class SessionSettings
{
    /// <summary>A session ends after this long in which the person neither typed nor clicked.</summary>
    public TimeSpan IdleTimeout { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>A session ends this long after sign-in, however active it is.</summary>
    public TimeSpan AbsoluteTimeout { get; set; } = TimeSpan.FromHours(8);
}

public static class Sessions
{
    public const string Claim = "sid";

    public static Guid UserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static Guid? SessionId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(Claim), out var id) ? id : null;

    /// <summary>The sessions that no request can use any more.</summary>
    public static IQueryable<Session> Over(
        this IQueryable<Session> sessions, DateTimeOffset now, SessionSettings settings)
    {
        var idleLimit = now - settings.IdleTimeout;
        var absoluteLimit = now - settings.AbsoluteTimeout;
        return sessions.Where(s => s.LastSeenAt <= idleLimit || s.CreatedAt <= absoluteLimit);
    }

    public static async Task ValidateAsync(CookieValidatePrincipalContext context)
    {
        // Only the API needs to know who asks. The files of the app load even when the database is down.
        if (!context.HttpContext.Request.Path.StartsWithSegments("/api")
            || context.Principal?.SessionId() is not { } id)
        {
            context.RejectPrincipal();
            return;
        }

        var services = context.HttpContext.RequestServices;
        var settings = services.GetRequiredService<SessionSettings>();
        var now = services.GetRequiredService<TimeProvider>().GetUtcNow();
        var idleLimit = now - settings.IdleTimeout;
        var absoluteLimit = now - settings.AbsoluteTimeout;
        var request = context.HttpContext.Request;

        // A screen that still shows someone else gets nothing, and renews nothing.
        var shown = request.Headers[ApiHeaders.User];
        if (shown.Count > 0 && shown != context.Principal.UserId().ToString())
        {
            context.RejectPrincipal();
            return;
        }

        var live = services.GetRequiredService<AppDbContext>().Sessions
            .Where(s => s.Id == id && s.LastSeenAt > idleLimit && s.CreatedAt > absoluteLimit);
        var cancellation = context.HttpContext.RequestAborted;

        // What the client sends by itself only checks. Otherwise one statement checks and renews the session.
        var isLive = request.Headers.ContainsKey(ApiHeaders.Automatic)
            ? await live.AnyAsync(cancellation)
            : await live.ExecuteUpdateAsync(
                update => update.SetProperty(s => s.LastSeenAt, now), cancellation) > 0;
        if (!isLive)
        {
            context.RejectPrincipal();
        }
    }
}
