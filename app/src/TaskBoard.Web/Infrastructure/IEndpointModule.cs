namespace TaskBoard.Web.Infrastructure;

/// <summary>
/// One per feature. Implementations are found by reflection, so adding a feature means adding files under
/// <c>Features/</c> and nothing else.
/// </summary>
public interface IEndpointModule
{
    void Map(ApiRoutes routes);
}

/// <summary>
/// The route groups a feature can attach to. All of them require an anti-forgery token on writes.
/// </summary>
/// <param name="Public"><c>/api</c>, open to signed-out callers. Only for signing in.</param>
/// <param name="Api"><c>/api</c>, signed-in Users only.</param>
/// <param name="Board">
/// <c>/api/boards/{boardId}</c>, Members of that Board only; everyone else gets 404.
/// Handlers can take a <see cref="BoardMember"/> parameter.
/// </param>
public sealed record ApiRoutes(RouteGroupBuilder Public, RouteGroupBuilder Api, RouteGroupBuilder Board);

public static class EndpointModules
{
    public static void MapApi(this WebApplication app)
    {
        var root = app.MapGroup("/api");
        root.AddEndpointFilter<AntiforgeryFilter>();

        var api = root.MapGroup("").RequireAuthorization();
        var board = api.MapGroup("/boards/{boardId:guid}");
        board.WithMetadata(new MembersOnly());
        var routes = new ApiRoutes(root.MapGroup("").AllowAnonymous(), api, board);

        var modules = typeof(EndpointModules).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IEndpointModule)));
        foreach (var type in modules)
        {
            ((IEndpointModule)Activator.CreateInstance(type)!).Map(routes);
        }

        // Without this an unknown API address would fall through to index.html.
        app.Map("/api/{**rest}", () => Results.NotFound());
    }
}
