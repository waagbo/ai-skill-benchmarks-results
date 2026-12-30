using Microsoft.AspNetCore.Identity;
using TaskBoard.Data;
using TaskBoard.Data.Entities;

namespace TaskBoard.Server;

/// <summary>Sign-in with email and password, kept in a cookie. There is no registration.</summary>
internal static class SignIn
{
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.AddAuthorization();

        // IdentityOptions.Stores.SchemaVersion stays at its default: another one changes the EF model.
        services.AddIdentityCore<User>()
            .AddEntityFrameworkStores<TaskBoardDbContext>()
            .AddSignInManager();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "TaskBoard.Auth";

            // Another site cannot send requests in the name of the user.
            options.Cookie.SameSite = SameSiteMode.Strict;

            // An API answers with a status code, not with a redirect to a sign-in page. The events are set
            // one by one, because Identity uses another one to check that the user still exists.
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

        return services;
    }
}
