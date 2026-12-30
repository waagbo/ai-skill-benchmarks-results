using Microsoft.AspNetCore.Antiforgery;
using TaskBoard.Shared;

namespace TaskBoard.Web.Security;

/// <summary>Refuses a change that does not carry the anti-forgery token, sign-in included.</summary>
public sealed class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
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
                return Problems.Of(StatusCodes.Status400BadRequest, ErrorCodes.Antiforgery,
                    "The page is out of date. Reload it and try again.");
            }
        }

        return await next(context);
    }
}
