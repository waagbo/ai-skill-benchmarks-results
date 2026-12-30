using TaskBoard.Shared;

namespace TaskBoard.Server.Features.Auth;

public static class CsrfProtection
{
    /// <summary>Refuses every state-changing API request without <see cref="Csrf.HeaderName"/>. See <see cref="Csrf"/>.</summary>
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var method = context.Request.Method;
        var changesState = !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));
        if (changesState && context.Request.Path.StartsWithSegments("/api") && !context.Request.Headers.ContainsKey(Csrf.HeaderName))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await next();
    });
}
