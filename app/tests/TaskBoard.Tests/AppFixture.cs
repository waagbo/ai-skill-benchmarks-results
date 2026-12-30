using System.Net;
using System.Net.Http.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

/// <summary>Starts the whole application once, with an empty throw-away database. Needs Docker.</summary>
public class AppFixture : IAsyncLifetime
{
    private DistributedApplication app = null!;
    private Uri address = null!;

    public async Task InitializeAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.TaskBoard_AppHost>(
            ["TaskBoard:Persist=false"], timeout.Token);
        app = await builder.BuildAsync(timeout.Token);
        await app.StartAsync(timeout.Token);
        await app.Services.GetRequiredService<ResourceNotificationService>()
            .WaitForResourceAsync("web", KnownResourceStates.Running, timeout.Token);
        address = app.GetEndpoint("web", "http");

        // "Running" means the process has started; wait until it has migrated, seeded and is listening.
        using var probe = new HttpClient { BaseAddress = address };
        while (true)
        {
            try
            {
                if ((await probe.GetAsync("/", timeout.Token)).IsSuccessStatusCode)
                    return;
            }
            catch (HttpRequestException) { }
            await Task.Delay(500, timeout.Token);
        }
    }

    public HttpClient Anonymous(bool csrfHeader = true)
    {
        var client = new HttpClient(new HttpClientHandler { CookieContainer = new CookieContainer() }) { BaseAddress = address };
        if (csrfHeader)
            client.DefaultRequestHeaders.Add(ApiHeaders.Csrf, "1");
        return client;
    }

    public async Task<HttpClient> SignInAsync(string user)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest($"{user}@example.test", "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }

    public async Task DisposeAsync() => await app.DisposeAsync();
}
