namespace TaskBoard.Web.Infrastructure;

/// <summary>
/// One feature's share of the server. Implementations are found by reflection, so adding a feature
/// means adding a folder under <c>Features</c> and editing no central file.
/// </summary>
public interface IFeature
{
    void AddServices(IServiceCollection services) { }

    /// <summary>Routes are relative to <c>/api</c> and require a signed-in User unless they say otherwise.</summary>
    void MapEndpoints(RouteGroupBuilder api) { }
}

public static class Features
{
    private static readonly IReadOnlyList<IFeature> All = typeof(IFeature).Assembly.GetTypes()
        .Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(IFeature)))
        .OrderBy(type => type.FullName, StringComparer.Ordinal)
        .Select(type => (IFeature)Activator.CreateInstance(type)!)
        .ToList();

    public static void AddFeatures(this IServiceCollection services)
    {
        foreach (var feature in All)
        {
            feature.AddServices(services);
        }
    }

    public static void MapFeatures(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api").RequireAuthorization();
        foreach (var feature in All)
        {
            feature.MapEndpoints(api);
        }

        // Without this, an unknown API address would be answered with the client's index.html.
        api.Map("{**rest}", Problems.NotFound);
    }
}
