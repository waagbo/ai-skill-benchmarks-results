namespace TaskBoard.Server.Infrastructure;

/// <summary>
/// One slice of the server. Every class implementing this is picked up at startup, so a new feature
/// is a new folder under <c>Features/</c> and no edit to <c>Program.cs</c>.
/// </summary>
public interface IFeature
{
    void AddServices(IServiceCollection services)
    {
    }

    /// <summary>Endpoints require a signed-in user, and changes an anti-forgery token, without saying so.</summary>
    void MapEndpoints(IEndpointRouteBuilder app);
}

public static class FeatureDiscovery
{
    private static readonly IFeature[] Features = typeof(IFeature).Assembly.GetTypes()
        .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IFeature)))
        .Select(type => (IFeature)Activator.CreateInstance(type)!)
        .ToArray();

    public static void AddFeatures(this IServiceCollection services)
    {
        foreach (var feature in Features)
        {
            feature.AddServices(services);
        }
    }

    public static void MapFeatures(this IEndpointRouteBuilder app)
    {
        foreach (var feature in Features)
        {
            feature.MapEndpoints(app);
        }
    }
}
