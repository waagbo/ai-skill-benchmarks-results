using TaskBoard.Shared.Api;

namespace TaskBoard.Server.Web;

public static class SecurityHeaders
{
    // 'wasm-unsafe-eval' lets the browser compile the client's WebAssembly, not run text as script.
    // Inline styles are allowed because Blazor and Fluent UI set style attributes.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            // Set when the response starts, so that an error answer, which clears the headers, has them too.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.XContentTypeOptions = "nosniff";
                headers.XFrameOptions = "DENY";
                headers["Referrer-Policy"] = "no-referrer";
                headers.ContentSecurityPolicy = ContentSecurityPolicy;

                var path = context.Request.Path;
                if (path.StartsWithSegments(ApiRoutes.Api) || path.StartsWithSegments(ApiRoutes.AntiforgeryToken))
                {
                    headers.CacheControl = "no-store";
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
}
