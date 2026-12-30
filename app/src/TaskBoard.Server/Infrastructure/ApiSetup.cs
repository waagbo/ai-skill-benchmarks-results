using Microsoft.AspNetCore.Antiforgery;

namespace TaskBoard.Server.Infrastructure;

public static class ApiSetup
{
    public static void MapApi(this WebApplication app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();
        api.AddEndpointFilter(RequireAntiforgeryToken);

        foreach (var endpoints in Implementations.Of<IEndpoints>())
        {
            endpoints.Map(api);
        }

        // Unknown API addresses must not fall through to the client's index.html.
        api.Map("/{**rest}", () => Results.NotFound());
    }

    private static async ValueTask<object?> RequireAntiforgeryToken(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var method = http.Request.Method;
        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method) && !HttpMethods.IsOptions(method))
        {
            try
            {
                await http.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                return Results.Problem("The anti-forgery token is missing or no longer valid.", statusCode: StatusCodes.Status400BadRequest);
            }
        }

        return await next(context);
    }
}
