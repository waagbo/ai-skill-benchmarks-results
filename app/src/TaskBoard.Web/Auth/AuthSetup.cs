using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public static class AuthSetup
{
    public static void AddTaskBoardAuth(this WebApplicationBuilder builder)
    {
        var services = builder.Services;
        var cookieSecurity = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddSingleton(provider =>
            provider.GetRequiredService<IConfiguration>().GetSection("Session").Get<SessionSettings>()
            ?? new SessionSettings());

        services.AddIdentityCore<AppUser>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();
        services.AddOptions<IdentityOptions>().Configure<IConfiguration>((options, configuration) =>
        {
            options.Lockout.MaxFailedAccessAttempts = configuration.GetValue("Lockout:MaxFailedAttempts", 5);
            options.Lockout.DefaultLockoutTimeSpan =
                configuration.GetValue("Lockout:Duration", TimeSpan.FromMinutes(5));
        });

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme);
        services.AddOptions<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(
                IdentityConstants.ApplicationScheme)
            .Configure<SessionSettings>((options, session) =>
            {
                options.Cookie.Name = "TaskBoard.Session";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = cookieSecurity;
                options.ExpireTimeSpan = session.AbsoluteTimeout;
                options.SlidingExpiration = false;
                options.Events.OnValidatePrincipal = Sessions.ValidateAsync;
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

        // Whatever does not say otherwise is for signed-in users only.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddAntiforgery(options =>
        {
            options.HeaderName = ApiHeaders.Antiforgery;
            options.Cookie.Name = "TaskBoard.Antiforgery";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = cookieSecurity;
        });
    }
}
