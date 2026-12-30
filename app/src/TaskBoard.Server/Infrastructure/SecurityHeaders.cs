namespace TaskBoard.Server.Infrastructure;

public static class SecurityHeaders
{
    // 'wasm-unsafe-eval' lets Blazor compile WebAssembly. Fluent UI sets style attributes and adds
    // <style> elements, so styles need 'unsafe-inline'. Scripts get no such allowance.
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; " +
        "base-uri 'self'; frame-ancestors 'none'; form-action 'self'";

    /// <summary>Puts the headers on every response, refusals included, so it must run first.</summary>
    public static void UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = ContentSecurityPolicy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cross-Origin-Opener-Policy"] = "same-origin";
            headers["Cross-Origin-Resource-Policy"] = "same-origin";
            headers["Permissions-Policy"] = "camera=(), geolocation=(), microphone=()";
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                // What a signed-in user was shown must not be readable from a cache afterwards.
                headers.CacheControl = "no-store";
            }

            return next(context);
        });
}
