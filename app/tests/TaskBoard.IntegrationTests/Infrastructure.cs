using System.Net.Http.Json;
using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Testing;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using TaskBoard.IntegrationTests;

[assembly: AssemblyFixture(typeof(AppFixture))]

namespace TaskBoard.IntegrationTests;

/// <summary>
/// Starts the AppHost once for all tests: a real PostgreSQL in Docker and the web application.
/// Tests talk to their own in-process servers on that database, so they can control time and settings.
/// </summary>
public sealed class AppFixture : IAsyncLifetime
{
    private DistributedApplication? _app;
    private WebServer? _server;

    public DistributedApplication App => _app!;
    public string ConnectionString { get; private set; } = "";

    /// <summary>The server most tests share.</summary>
    public WebServer Server => _server!;

    public async ValueTask InitializeAsync()
    {
        var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(5)).Token;
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<TaskBoard.AppHost.AppHostMarker>(
            ["--Database:Persist=false"], cancellation);
        _app = await builder.BuildAsync(cancellation);
        await _app.StartAsync(cancellation);
        await _app.ResourceNotifications.WaitForResourceAsync("web", KnownResourceStates.Running, cancellation);
        ConnectionString = (await _app.GetConnectionStringAsync("taskboard", cancellation))!;
        _server = new WebServer(ConnectionString);
    }

    public async ValueTask DisposeAsync()
    {
        if (_server is not null)
        {
            await _server.DisposeAsync();
        }

        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}

/// <summary>The web application, in the test process, on the real database.</summary>
public sealed class WebServer(
    string connectionString,
    Action<IWebHostBuilder>? configure = null,
    string environment = "Development") : WebApplicationFactory<TaskBoard.Web.WebMarker>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
        configure?.Invoke(builder);
    }
}

/// <summary>One browser: it keeps its own cookies and sends the anti-forgery token like the client does.</summary>
public sealed class Browser(HttpClient http) : IDisposable
{
    public const string Password = "Passw0rd!";

    private string? _token;

    public HttpClient Http => http;

    public async Task<HttpResponseMessage> SignInAsync(string email, string password = Password)
    {
        var response = await SendAsync(HttpMethod.Post, "api/auth/login", new LoginRequest(email, password));

        // A token belongs to the user who is signed in.
        _token = null;
        return response;
    }

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        if (method != HttpMethod.Get)
        {
            request.Headers.Add(ApiHeaders.Antiforgery, await TokenAsync());
        }

        return await http.SendAsync(request, TestContext.Current.CancellationToken);
    }

    public async Task<T> GetAsync<T>(string url)
    {
        var response = await SendAsync(HttpMethod.Get, url);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(TestContext.Current.CancellationToken))!;
    }

    public async Task<string> TokenAsync()
    {
        _token ??= (await http.GetFromJsonAsync<AntiforgeryDto>(
            "api/auth/antiforgery", TestContext.Current.CancellationToken))!.Token;
        return _token;
    }

    public void Dispose() => http.Dispose();
}

public static class Browsers
{
    public static Browser Browser(this WebServer server) => new(server.CreateClient());

    public static async Task<Browser> SignedInAsync(this WebServer server, string email)
    {
        var browser = server.Browser();
        (await browser.SignInAsync(email)).EnsureSuccessStatusCode();
        return browser;
    }
}

public static class Users
{
    /// <summary>A user of the test's own, so that a lockout does not disturb other tests.</summary>
    public static async Task<string> NewUserAsync(this WebServer server, string name = "Test User")
    {
        await using var scope = server.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"{Guid.NewGuid():N}@example.test";
        var result = await users.CreateAsync(
            new AppUser { UserName = email, Email = email, DisplayName = name }, IntegrationTests.Browser.Password);
        Assert.True(result.Succeeded);
        return email;
    }
}
