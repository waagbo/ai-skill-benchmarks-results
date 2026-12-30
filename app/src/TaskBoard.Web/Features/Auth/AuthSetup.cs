using Microsoft.AspNetCore.Identity;
using TaskBoard.Web.Data;

namespace TaskBoard.Web.Features.Auth;

public static class AuthSetup
{
    public static void AddCookieSignIn(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddAuthorization();
        services.AddIdentityCore<User>(options => options.User.RequireUniqueEmail = true)
            .AddSignInManager()
            .AddEntityFrameworkStores<AppDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            // Strict keeps other sites from making requests with the session (CSRF).
            options.Cookie.SameSite = SameSiteMode.Strict;
            // The client is a Blazor app: answer with a status, never a redirect.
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
    }
}
