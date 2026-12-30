using Microsoft.Extensions.DependencyInjection;
using Microsoft.FluentUI.AspNetCore.Components;
using TaskBoard.Client.Api;

namespace TaskBoard.Client;

public static class ClientServices
{
    public static void AddTaskBoardClient(this IServiceCollection services, Func<IServiceProvider, HttpClient> http)
    {
        services.AddFluentUIComponents();
        services.AddScoped<SessionState>();
        services.AddScoped<UnsavedInput>();
        services.AddScoped<Notices>();
        services.AddScoped<PageEvents>();
        services.AddScoped(provider => new ApiClient(
            http(provider),
            provider.GetRequiredService<TimeProvider>(),
            provider.GetRequiredService<SessionState>()));
    }
}
