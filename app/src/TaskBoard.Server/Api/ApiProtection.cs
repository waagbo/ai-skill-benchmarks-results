using TaskBoard.Shared;

namespace TaskBoard.Server.Api;

public static class ApiProtection
{
    /// <summary>
    /// For everything under <c>/api</c>: a request that changes data needs the anti-forgery header
    /// (see <see cref="ApiHeaders"/>), and no answer is kept in the browser's cache.
    /// </summary>
    public static void UseApiProtection(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        if (request.Path.StartsWithSegments("/api"))
        {
            context.Response.Headers.CacheControl = "no-store";

            var reads = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method)
                || HttpMethods.IsOptions(request.Method);
            if (!reads && request.Headers[ApiHeaders.AntiForgery] != ApiHeaders.AntiForgeryValue)
            {
                await Results.Problem("The anti-forgery header is missing.", statusCode: StatusCodes.Status400BadRequest)
                    .ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    });
}
