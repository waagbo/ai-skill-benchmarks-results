using TaskBoard.Shared;

namespace TaskBoard.Web.Features;

/// <summary>See <see cref="ApiHeaders.CsrfName"/>.</summary>
public sealed class CsrfFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        var safe = HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method);

        return safe || request.Headers[ApiHeaders.CsrfName] == ApiHeaders.CsrfValue
            ? await next(context)
            : Results.StatusCode(StatusCodes.Status400BadRequest);
    }
}
