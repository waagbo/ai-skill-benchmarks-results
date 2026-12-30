using TaskBoard.Web.Api;

namespace TaskBoard.Web.Security;

public static class WebSecurity
{
    /// <summary>The header that the client adds to every request. Another site cannot add it without the server's permission.</summary>
    public const string OwnPageHeader = "X-TaskBoard";

    // Scripts come only from the app itself; 'wasm-unsafe-eval' lets the .NET runtime compile WebAssembly.
    // Fluent UI sets styles inline, so styles allow that.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static void UseSecurityHeaders(this IApplicationBuilder app) => app.Use((context, next) =>
    {
        // Set as the answer starts, so that an error handler that clears the response keeps them.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "no-referrer";
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                headers.CacheControl = "no-store";
            }

            return Task.CompletedTask;
        });
        return next(context);
    });

    /// <summary>Refuses changes that a page of another site or origin could send (cross-site request forgery).</summary>
    public static void UseOwnPageCheck(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var method = context.Request.Method;
        var changes = !(HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method));
        if (changes && context.Request.Path.StartsWithSegments("/api") && !context.Request.Headers.ContainsKey(OwnPageHeader))
        {
            await Refusals.Refuse(StatusCodes.Status400BadRequest, "csrf", "The request did not come from the task board.").ExecuteAsync(context);
            return;
        }

        await next(context);
    });
}
