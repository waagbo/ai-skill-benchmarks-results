using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Npgsql;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Server.Tests.Postgres))]

namespace TaskBoard.Server.Tests;

/// <summary>One PostgreSQL server for the whole run. Every <see cref="TestApp"/> gets its own database in it.</summary>
public sealed class Postgres : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:16")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();

    public string NewDatabase() => new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
    {
        Database = "t" + Guid.NewGuid().ToString("N"),
    }.ConnectionString;
}

/// <summary>The real server on a real database. Only the clock is faked.</summary>
public sealed class TestApp(string connectionString, string environment = "Development") : WebApplicationFactory<Program>
{
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    public string ConnectionString => connectionString;

    public Dictionary<string, string> Settings { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:taskboard", connectionString);
        foreach (var (key, value) in Settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    public Browser NewBrowser(string baseAddress = "http://localhost") => new(CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri(baseAddress),
        AllowAutoRedirect = false,
    }));

    public async Task<Browser> SignedIn(string name = "alice")
    {
        var browser = NewBrowser();
        var response = await browser.SignIn($"{name}@example.test", "Passw0rd!");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return browser;
    }
}

/// <summary>What the client does: keeps cookies and sends the antiforgery token with every change.</summary>
public sealed class Browser(HttpClient http)
{
    public HttpClient Http => http;

    public Task<HttpResponseMessage> SignIn(string email, string password) =>
        Post("/api/session", new SignInRequest(email, password));

    public Task<HttpResponseMessage> Get(string url) => http.GetAsync(url, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> Post(string url, object? body = null) => Send(HttpMethod.Post, url, body);

    public Task<HttpResponseMessage> Put(string url, object body) => Send(HttpMethod.Put, url, body);

    public Task<HttpResponseMessage> Delete(string url) => Send(HttpMethod.Delete, url, null);

    public async Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body)
    {
        var answer = await http.GetAsync("/api/antiforgery", TestContext.Current.CancellationToken);
        if (!answer.IsSuccessStatusCode)
        {
            return answer;
        }

        var token = await answer.Content.ReadFromJsonAsync<AntiforgeryDto>(TestContext.Current.CancellationToken);
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body, body.GetType()),
        };
        request.Headers.Add("X-XSRF-TOKEN", token!.Token);
        return await http.SendAsync(request, TestContext.Current.CancellationToken);
    }
}

public static class ResponseExtensions
{
    public static async Task<T> Read<T>(this Task<HttpResponseMessage> response)
    {
        var message = await response;
        var text = await message.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(message.IsSuccessStatusCode, $"{(int)message.StatusCode} {text}");
        return text.Length == 0 ? default! : System.Text.Json.JsonSerializer.Deserialize<T>(text, System.Text.Json.JsonSerializerOptions.Web)!;
    }

    public static async Task<string> Refused(this Task<HttpResponseMessage> response, HttpStatusCode status)
    {
        var message = await response;
        var text = await message.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(status == message.StatusCode, $"expected {(int)status}, got {(int)message.StatusCode} {text}");
        return text.Length == 0 ? "" : System.Text.Json.JsonSerializer.Deserialize<ErrorDto>(text, System.Text.Json.JsonSerializerOptions.Web)!.Message;
    }
}
