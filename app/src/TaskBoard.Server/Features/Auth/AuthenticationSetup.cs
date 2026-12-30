using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Server.Data;

namespace TaskBoard.Server.Features.Auth;

public static class AuthenticationSetup
{
    /// <summary>Cookie sign-in on the client's own origin (ADR-0001), over plain HTTP on localhost.</summary>
    public static void AddAppAuthentication(this WebApplicationBuilder builder)
    {
        var services = builder.Services;

        // Keys live in the database so that sign-in cookies stay valid across restarts.
        services.AddDataProtection().PersistKeysToDbContext<AppDbContext>().SetApplicationName("TaskBoard");

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddSignInManager()
            .AddEntityFrameworkStores<AppDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization();
        services.AddAntiforgery(options => options.HeaderName = ApiHeaders.Antiforgery);
    }
}
