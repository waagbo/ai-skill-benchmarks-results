using Microsoft.AspNetCore.Components;

namespace TaskBoard.Client.Api;

/// <summary>Marks a feature's typed API client. Every implementation is registered, so adding one edits no central file.</summary>
public interface IApiClient;

public static class ApiSetup
{
    public static void AddApi(this IServiceCollection services, Uri baseAddress)
    {
        services.AddScoped<BoardNotFoundSignal>();
        services.AddScoped(provider => new HttpClient(
            new ApiHandler(
                provider.GetRequiredService<NavigationManager>(), provider.GetRequiredService<BoardNotFoundSignal>())
            {
                InnerHandler = new HttpClientHandler(),
            })
        {
            BaseAddress = baseAddress,
        });

        foreach (var client in typeof(ApiSetup).Assembly.GetTypes()
                     .Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(IApiClient))))
        {
            services.AddScoped(client);
        }
    }
}
