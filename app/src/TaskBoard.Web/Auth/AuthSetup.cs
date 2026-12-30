using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Auth;

public static class AuthSetup
{
    public const string Scheme = "TaskBoard";

    public const string SessionClaim = "sid";

    public static void AddSignIn(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(TimeProvider.System);
        var lockout = builder.Configuration.GetSection("Lockout");
        builder.Services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.MaxFailedAccessAttempts = lockout.GetValue("MaxFailedAttempts", 5);
                options.Lockout.DefaultLockoutTimeSpan = lockout.GetValue("Duration", TimeSpan.FromMinutes(5));
            })
            .AddEntityFrameworkStores<AppDbContext>();
        // OWASP's figure for PBKDF2-HMAC-SHA512; Identity's own default is 100,000.
        builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 220_000);
        builder.Services.AddScoped<SignInService>();

        var section = builder.Configuration.GetSection("Session");
        builder.Services.Configure<SessionTimeouts>(section);
        builder.Services.AddScoped<SessionStore>();

        var development = builder.Environment.IsDevelopment();
        builder.Services.AddAuthentication(Scheme).AddCookie(Scheme, options =>
        {
            options.Cookie.Name = "taskboard";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            // Local development answers on plain HTTP; everywhere else the cookie only travels over HTTPS.
            options.Cookie.SecurePolicy = development ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            options.ExpireTimeSpan = section.Get<SessionTimeouts>()?.AbsoluteTimeout ?? new SessionTimeouts().AbsoluteTimeout;
            options.SlidingExpiration = false;

            options.Events.OnValidatePrincipal = CheckSessionAsync;
            // An API answers with a status code; there is no sign-in page on the server to redirect to.
            options.Events.OnRedirectToLogin = context => SetStatus(context, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => SetStatus(context, StatusCodes.Status403Forbidden);
        });
        builder.Services.AddAuthorization();
    }

    private static async Task CheckSessionAsync(CookieValidatePrincipalContext context)
    {
        // The app's own files are public. Checking the sign-in for them would tie them to the database.
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            context.RejectPrincipal();
            return;
        }

        var sessions = context.HttpContext.RequestServices.GetRequiredService<SessionStore>();
        var id = context.Principal?.FindFirst(SessionClaim)?.Value;
        if (!Guid.TryParse(id, out var sessionId) || !await sessions.UseAsync(sessionId, context.HttpContext.RequestAborted))
        {
            context.RejectPrincipal();
        }
    }

    private static Task SetStatus(RedirectContext<CookieAuthenticationOptions> context, int status)
    {
        context.Response.StatusCode = status;
        return Task.CompletedTask;
    }
}
