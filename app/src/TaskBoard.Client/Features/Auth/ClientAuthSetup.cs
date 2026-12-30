using Microsoft.AspNetCore.Components.Authorization;
using TaskBoard.Client.Api;

namespace TaskBoard.Client.Features.Auth;

public static class ClientAuthSetup
{
    /// <summary>Registers the session and the one HttpClient that features inject to call the API.</summary>
    public static IServiceCollection AddClientAuth(this IServiceCollection services, Uri baseAddress)
    {
        services.AddAuthorizationCore();
        services.AddSingleton<Session>(_ =>
        {
            var session = new Session();
            session.Http = new HttpClient(new ApiHandler(session.Expire)) { BaseAddress = baseAddress };
            return session;
        });
        services.AddSingleton<AuthenticationStateProvider>(sp => sp.GetRequiredService<Session>());
        services.AddSingleton(sp => sp.GetRequiredService<Session>().Http);
        return services;
    }
}
