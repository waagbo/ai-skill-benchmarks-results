using TaskBoard.Contracts;

namespace TaskBoard.Server.Endpoints;

public static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");
        api.AddEndpointFilter(RequireApiHeader);

        api.MapAuth();
        api.MapBoards();

        // Unknown API addresses must not fall through to the client's index.html.
        api.MapFallback("{**path}", () => TypedResults.NotFound());
    }

    private static async ValueTask<object?> RequireApiHeader(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var request = context.HttpContext.Request;
        if (!HttpMethods.IsGet(request.Method) && !request.Headers.ContainsKey(ApiHeaders.Name))
        {
            return TypedResults.Problem($"The {ApiHeaders.Name} header is required.", statusCode: 400);
        }

        return await next(context);
    }
}
