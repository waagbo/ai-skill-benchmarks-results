using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Auth;

public static class SignInSetup
{
    /// <summary>ASP.NET Core Identity with a session cookie, and anti-forgery tokens for changes.</summary>
    public static IServiceCollection AddSignIn(this IServiceCollection services, IConfiguration configuration, bool development)
    {
        // Development serves http://localhost:5080. Everywhere else the cookies are sent over HTTPS only.
        var secure = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddAuthorization();
        services.AddIdentityCore<AppUser>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();
        services.Configure<IdentityOptions>(configuration.GetSection("Identity"));

        services.AddSingleton<SignInGate>();
        var session = new SessionSettings(configuration.GetValue("Session:RenewAfter", TimeSpan.FromHours(1)));
        services.AddSingleton(session);
        services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = "taskboard.session";
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SameSite = SameSiteMode.Strict;
            cookie.Cookie.SecurePolicy = secure;
            cookie.ExpireTimeSpan = Sessions.Lifetime;
            cookie.SlidingExpiration = true;

            cookie.Events.OnValidatePrincipal = Sessions.ValidateAsync;
            // Renew from one hour of age, not from half of the 14 days, so that they count from the last use.
            cookie.Events.OnCheckSlidingExpiration = context =>
            {
                context.ShouldRenew = context.ElapsedTime > session.RenewAfter;
                return Task.CompletedTask;
            };
            // An API answers with a status, never with a redirect to a sign-in page.
            cookie.Events.OnRedirectToLogin = context => Answer(context, StatusCodes.Status401Unauthorized);
            cookie.Events.OnRedirectToAccessDenied = context => Answer(context, StatusCodes.Status403Forbidden);
        });

        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.HeaderName = ApiRoutes.AntiforgeryHeader;
            antiforgery.Cookie.Name = "taskboard.antiforgery";
            antiforgery.Cookie.SameSite = SameSiteMode.Strict;
            antiforgery.Cookie.SecurePolicy = secure;
            antiforgery.SuppressXFrameOptionsHeader = true; // Every response already forbids framing.
        });

        return services;
    }

    private static Task Answer(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
