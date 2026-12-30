using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace TaskBoard.Web.Features.Auth;

/// <summary>
/// On sign-in, hides the session cookie the browser sent. Otherwise the cookie handler would renew that
/// session with the new user, and whoever held the old cookie would become that user.
/// </summary>
public static class PresentedSession
{
    private const string SessionIdClaim = "Microsoft.AspNetCore.Authentication.Cookies-SessionId";
    private static readonly object Item = new();

    /// <summary>Must run before authentication.</summary>
    public static void UseFreshSessionOnSignIn(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        if (context.Request.Path.Equals("/api/auth/sign-in", StringComparison.OrdinalIgnoreCase))
        {
            var options = context.RequestServices.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                .Get(IdentityConstants.ApplicationScheme);
            var name = options.Cookie.Name!;
            if (context.Request.Cookies[name] is { } value)
            {
                context.Items[Item] = options.TicketDataFormat.Unprotect(value)?.Principal.FindFirst(SessionIdClaim)?.Value;
                var others = context.Request.Cookies.Where(cookie => cookie.Key != name)
                    .Select(cookie => $"{cookie.Key}={Uri.EscapeDataString(cookie.Value)}");
                context.Request.Headers[HeaderNames.Cookie] = string.Join("; ", others);
            }
        }

        return next(context);
    });

    /// <summary>Ends the session the browser had, once the new sign-in has succeeded.</summary>
    public static async Task EndPresentedSessionAsync(this HttpContext context, DatabaseTicketStore store)
    {
        if (context.Items[Item] is string key)
        {
            await store.RemoveAsync(key);
        }
    }
}
