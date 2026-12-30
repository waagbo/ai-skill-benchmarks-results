using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.Server.Security;

public static class SecuritySetup
{
    public const string LoginRateLimit = "login";

    public const string AddMemberRateLimit = "add-member";

    public static void AddSecurity(this WebApplicationBuilder builder)
    {
        builder.Services.AddIdentityCore<AppUser>(identity =>
            {
                identity.User.RequireUniqueEmail = true;
                identity.Lockout.MaxFailedAccessAttempts = 5;
                identity.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager();

        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies(cookies => cookies.ApplicationCookie!.Configure(cookie =>
            {
                cookie.Cookie.Name = "TaskBoard.Auth";
                cookie.Cookie.HttpOnly = true;
                cookie.Cookie.SameSite = SameSiteMode.Strict;
                // Development runs on http://localhost. Everywhere else the cookie only travels over HTTPS.
                cookie.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
                    ? CookieSecurePolicy.SameAsRequest
                    : CookieSecurePolicy.Always;
                cookie.ExpireTimeSpan = Sessions.Lifetime;
                cookie.SlidingExpiration = true;

                // An API answers with a status code. The client shows the sign-in page itself.
                cookie.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
                cookie.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
                cookie.TrackSessions();
            }));

        // Every endpoint needs a signed-in user unless it says otherwise.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        var loginsPerMinute = builder.Configuration.GetValue("Security:LoginRequestsPerMinute", 30);
        var memberAddsPerMinute = builder.Configuration.GetValue("Security:MemberAddsPerMinute", 20);
        builder.Services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Slows down guessing across many accounts. The lockout protects a single account.
            limiter.AddPolicy(LoginRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = loginsPerMinute, Window = TimeSpan.FromMinutes(1) }));
            // The answer says whether an email address has a user, so it cannot be asked without end.
            limiter.AddPolicy(AddMemberRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.GetUserId(),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = memberAddsPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
    }

    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        // 'wasm-unsafe-eval' lets the browser compile WebAssembly. Fluent UI sets inline styles.
        headers.ContentSecurityPolicy =
            "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data:; font-src 'self' data:; connect-src 'self'; object-src 'none'; " +
            "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
        return next(context);
    });

    /// <summary>
    /// A page on another site cannot add a header of its own to a request without permission from this server,
    /// and the server gives none. So a change to data must carry the header. This adds to the SameSite cookie.
    /// </summary>
    public static void UseCsrfProtection(this WebApplication app) => app.Use((context, next) =>
    {
        var request = context.Request;
        var changesData = !HttpMethods.IsGet(request.Method)
            && !HttpMethods.IsHead(request.Method)
            && !HttpMethods.IsOptions(request.Method);

        if (changesData && request.Path.StartsWithSegments("/api") && !request.Headers.ContainsKey(ApiHeaders.Csrf))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        return next(context);
    });

    private static Task SetStatus(HttpResponse response, int status)
    {
        response.StatusCode = status;
        return Task.CompletedTask;
    }
}
