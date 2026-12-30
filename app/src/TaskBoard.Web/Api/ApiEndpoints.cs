using TaskBoard.Shared;

namespace TaskBoard.Web.Api;

public static class ApiEndpoints
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        // Everything under /api needs a signed-in user, except where an endpoint says otherwise.
        var api = app.MapGroup("/api")
            .RequireAuthorization()
            .AddEndpointFilter<ApiRequestFilter>();

        api.MapAuth();

        var boards = api.MapGroup("/boards");
        boards.MapBoards();

        // Everything about one board is limited to its members.
        var board = boards.MapGroup("/{boardId:guid}").AddEndpointFilter<BoardAccessFilter>();
        board.MapBoard();
        board.MapMembers();
        board.MapLabels();
        board.MapLists();
        board.MapCards();

        // Unknown API addresses must not fall through to the single-page application.
        app.Map("/api/{**path}", () => Results.NotFound());
    }
}

/// <summary>
/// Keeps answers out of caches, and protects requests that change something against cross-site
/// request forgery.
/// </summary>
internal sealed class ApiRequestFilter : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        var request = context.HttpContext.Request;
        return HttpMethods.IsGet(request.Method) || request.Headers.ContainsKey(ApiHeaders.Client)
            ? next(context)
            : ValueTask.FromResult<object?>(ApiResults.BadRequest($"The {ApiHeaders.Client} header is missing."));
    }
}
