using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

namespace TaskBoard.IntegrationTests;

/// <summary>The real server on a real PostgreSQL, started once for all tests, seeded as in Development.</summary>
public class AppFixture : IAsyncLifetime
{
    public PostgreSqlContainer Database { get; } = new PostgreSqlBuilder("postgres:18.6").Build();
    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Database.StartAsync();
        Factory = Start(Database.GetConnectionString());
    }

    public static WebApplicationFactory<Program> Start(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseEnvironment("Development")
            .UseSetting("ConnectionStrings:taskboard", connectionString));

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await Database.DisposeAsync();
    }

    public HttpClient Anonymous()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Add(Api.AntiForgeryHeader, "1");
        return client;
    }

    public async Task<HttpClient> SignIn(string user)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("api/auth/login",
            new LoginRequest($"{user}@example.test", "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

[CollectionDefinition("app")]
public class AppCollection : ICollectionFixture<AppFixture>;

public static class ClientExtensions
{
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<T> Get<T>(this HttpClient client, string url) =>
        (await client.GetFromJsonAsync<T>(url, Json))!;

    public static Task<BoardDto> Board(this HttpClient client, Guid id) => client.Get<BoardDto>($"api/boards/{id}");

    public static async Task<Guid> Create<T>(this HttpClient client, string url, T body)
    {
        var response = await client.PostAsJsonAsync(url, body, Json);
        Assert.True(response.IsSuccessStatusCode, $"{url}: {response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<CreatedResponse>())!.Id;
    }

    public static Task<Guid> NewBoard(this HttpClient client) =>
        client.Create("api/boards", new NameRequest("Test " + Guid.NewGuid().ToString("N")[..8]));

    public static async Task Expect(this Task<HttpResponseMessage> call, HttpStatusCode status)
    {
        var response = await call;
        Assert.True(status == response.StatusCode,
            $"expected {status}, got {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }
}
