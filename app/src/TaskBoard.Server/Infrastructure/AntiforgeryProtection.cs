using Microsoft.AspNetCore.Antiforgery;

namespace TaskBoard.Server.Infrastructure;

public static class AntiforgeryProtection
{
    public const string HeaderName = "X-XSRF-TOKEN";

    public static IServiceCollection AddAntiforgeryProtection(this IServiceCollection services) =>
        services.AddAntiforgery(options =>
        {
            options.HeaderName = HeaderName;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

    /// <summary>
    /// Refuses every state-changing request without a valid token, whatever the endpoint. Must run after
    /// authentication, because a token belongs to the user it was issued to.
    /// </summary>
    public static void UseAntiforgeryProtection(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
            // True without looking for a token on GET, HEAD, OPTIONS and TRACE.
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }

            await next(context);
        });
}
