using Microsoft.AspNetCore.Antiforgery;

namespace TaskBoard.Web.Infrastructure;

internal sealed class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method))
        {
            try
            {
                await antiforgery.ValidateRequestAsync(context.HttpContext);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem("Missing or invalid anti-forgery token.", statusCode: StatusCodes.Status400BadRequest);
            }
        }

        return await next(context);
    }
}
