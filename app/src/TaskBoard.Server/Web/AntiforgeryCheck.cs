using Microsoft.AspNetCore.Antiforgery;

namespace TaskBoard.Server.Web;

public static class AntiforgeryCheck
{
    /// <summary>
    /// Refuses every request that can change data without a valid anti-forgery token. It looks at the
    /// method, not at the endpoint, so a new endpoint cannot forget it.
    /// </summary>
    public static IApplicationBuilder UseAntiforgeryCheck(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var method = context.Request.Method;
            var reads = HttpMethods.IsGet(method) || HttpMethods.IsHead(method)
                || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);

            if (!reads)
            {
                try
                {
                    await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
                }
                catch (AntiforgeryValidationException)
                {
                    await Results.Problem(
                            statusCode: StatusCodes.Status400BadRequest,
                            detail: "The request could not be verified. Reload the page and try again.")
                        .ExecuteAsync(context);
                    return;
                }
            }

            await next(context);
        });
}
