namespace TaskBoard.Server.Api;

public static class ApiRegistration
{
    public static void MapApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();

        var areas = typeof(ApiRegistration).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IApiArea)));
        foreach (var type in areas)
            ((IApiArea)Activator.CreateInstance(type)!).Map(api);

        // Without this, an unknown /api path would fall through to the browser app's index.html.
        api.Map("{**rest}", () => Results.NotFound());
    }
}
