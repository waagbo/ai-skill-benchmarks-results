namespace TaskBoard.Server.Web;

public static class HttpsOnly
{
    /// <summary>
    /// Requires HTTPS: a plain request is redirected when the server knows its HTTPS port, and refused
    /// otherwise. Behind a proxy that ends TLS, set ASPNETCORE_FORWARDEDHEADERS_ENABLED=true.
    /// </summary>
    public static IApplicationBuilder UseHttpsOnly(this IApplicationBuilder app)
    {
        app.UseHsts();
        app.UseHttpsRedirection();
        return app.Use((context, next) =>
        {
            if (context.Request.IsHttps)
            {
                return next(context);
            }

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return context.Response.WriteAsync("HTTPS is required.");
        });
    }
}
