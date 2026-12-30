using TaskBoard.Shared;

namespace TaskBoard.Api;

public static class Security
{
    // 'wasm-unsafe-eval' runs the .NET runtime. Fluent UI adds its own style elements.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; font-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static void UseSecurity(this WebApplication app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        var isApi = request.Path.StartsWithSegments("/api");

        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            if (isApi)
            {
                headers.CacheControl = "no-store";
            }
            return Task.CompletedTask;
        });

        // Another site cannot add a custom header without a CORS permission, and there is none.
        if (isApi && !HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method)
            && !request.Headers.ContainsKey(ApiHeaders.Client))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await next();
    });
}
