using TaskBoard.Contracts;

namespace TaskBoard.Web.Security;

internal static class CsrfProtection
{
    /// <summary>
    /// Another site can make the browser send a request here, but not one with a custom header:
    /// that takes a CORS preflight, and CORS is not enabled.
    /// </summary>
    public static void UseCsrfHeader(this WebApplication app) => app.Use((context, next) =>
    {
        var method = context.Request.Method;
        var readOnly = HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

        return readOnly || context.Request.Headers.ContainsKey(ApiHeaders.Csrf)
            ? next(context)
            : Results.Problem("The request is missing a required header.", statusCode: StatusCodes.Status400BadRequest)
                .ExecuteAsync(context);
    });
}
