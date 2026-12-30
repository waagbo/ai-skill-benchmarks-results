namespace TaskBoard.Client.Services;

public static class ClientSetup
{
    public static IServiceCollection AddBoardClient(this IServiceCollection services) =>
        services.AddScoped<ApiClient>().AddScoped<CurrentUser>();
}
