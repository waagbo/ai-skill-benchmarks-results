using TaskBoard.Contracts;

namespace TaskBoard.Web.Endpoints;

public static class ApiProtection
{
    public static IApplicationBuilder UseApiProtection(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var request = context.Request;
        if (request.Path.StartsWithSegments("/api"))
        {
            context.Response.Headers.CacheControl = "no-store";

            var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);
            if (!safe && !request.Headers.ContainsKey(ApiHeaders.Csrf))
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                return;
            }
        }

        await next(context);
    });
}
