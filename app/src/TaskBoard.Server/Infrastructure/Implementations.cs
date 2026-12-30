namespace TaskBoard.Server.Infrastructure;

internal static class Implementations
{
    private static IEnumerable<Type> Types<T>() =>
        typeof(Implementations).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(T)));

    public static IEnumerable<T> Of<T>() => Types<T>().Select(type => (T)Activator.CreateInstance(type)!);

    public static void AddSeeders(this IServiceCollection services)
    {
        foreach (var type in Types<ISeeder>())
        {
            services.AddScoped(typeof(ISeeder), type);
        }
    }
}
