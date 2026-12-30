namespace TaskBoard.Client.Features.Auth;

public static class AuthClientSetup
{
    public static void AddAuthClient(this IServiceCollection services, Uri baseAddress)
    {
        services.AddSingleton<Session>();
        services.AddSingleton<ApiHandler>();
        services.AddSingleton(provider => new HttpClient(provider.GetRequiredService<ApiHandler>()) { BaseAddress = baseAddress });
        services.AddSingleton<AuthClient>();
    }
}
