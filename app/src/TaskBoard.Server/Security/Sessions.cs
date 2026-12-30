using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Security;

/// <summary>
/// Each sign-in gets an id that stays in its cookie. Signing out records the id, so the server refuses
/// the cookie afterwards. Deleting the cookie in one browser alone would leave a copy of it working.
/// </summary>
public static class Sessions
{
    /// <summary>A session ends this long after its last use.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromHours(8);

    private const string IdKey = "session";

    public static void TrackSessions(this CookieAuthenticationOptions cookie)
    {
        var signingIn = cookie.Events.OnSigningIn;
        cookie.Events.OnSigningIn = context =>
        {
            context.Properties.Items[IdKey] = Guid.NewGuid().ToString();
            return signingIn(context);
        };

        // What runs here already checks the security stamp of the user.
        var validate = cookie.Events.OnValidatePrincipal;
        cookie.Events.OnValidatePrincipal = async context =>
        {
            // An endpoint open to anyone has nothing to refuse, and a page load asks for very many files.
            var isPublic = context.HttpContext.GetEndpoint()?.Metadata.GetMetadata<IAllowAnonymous>() is not null;
            var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
            if (!isPublic && IdOf(context.Properties) is { } id && await db.EndedSessions.AnyAsync(s => s.Id == id))
            {
                context.RejectPrincipal();
                return;
            }

            await validate(context);
        };
    }

    public static async Task EndAsync(HttpContext http, AppDbContext db, string scheme)
    {
        var session = await http.AuthenticateAsync(scheme);
        if (IdOf(session.Properties) is not { } id)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        await db.EndedSessions.Where(s => s.ForgetAt < now).ExecuteDeleteAsync();
        // Two sign-outs of one session can arrive together.
        await db.Database.ExecuteSqlAsync(
            $"""INSERT INTO "EndedSessions" ("Id", "ForgetAt") VALUES ({id}, {now + Lifetime}) ON CONFLICT DO NOTHING""");
    }

    private static Guid? IdOf(AuthenticationProperties? properties) =>
        properties is not null && properties.Items.TryGetValue(IdKey, out var value) && Guid.TryParse(value, out var id)
            ? id
            : null;
}
