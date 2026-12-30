using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

internal static class AuthSetup
{
    public static void AddBoardAuthentication(this IHostApplicationBuilder builder)
    {
        builder.Services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<BoardDbContext>()
            .AddSignInManager();

        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "TaskBoard.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            // Plain HTTP on localhost in development.
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.SlidingExpiration = true;
            // Only the API challenges; page requests are redirected before authorization.
            options.Events.OnRedirectToLogin = context => Status(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context => Status(context.Response, StatusCodes.Status403Forbidden);
        });

        // Secure by default: an endpoint is anonymous only if it says so.
        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
    }

    /// <summary>Sends a signed-out visitor of any page to the sign-in page.</summary>
    public static void RedirectSignedOutPageRequests(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            var request = context.Request;
            var path = request.Path.Value ?? "";
            var isPage = (HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method))
                && !request.Path.StartsWithSegments("/api")
                && (!Path.HasExtension(path) || path.EndsWith(".html", StringComparison.OrdinalIgnoreCase));

            if (isPage
                && context.User.Identity?.IsAuthenticated != true
                && !path.Equals("/login", StringComparison.OrdinalIgnoreCase))
            {
                context.Response.Redirect("/login");
                return Task.CompletedTask;
            }

            return next(context);
        });

    public static void RequireCsrfHeader(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            var request = context.Request;
            var isRead = HttpMethods.IsGet(request.Method)
                || HttpMethods.IsHead(request.Method)
                || HttpMethods.IsOptions(request.Method);

            if (!isRead
                && request.Path.StartsWithSegments("/api")
                && !request.Headers.ContainsKey(ApiHeaders.Csrf))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return Task.CompletedTask;
            }

            return next(context);
        });

    private static Task Status(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
