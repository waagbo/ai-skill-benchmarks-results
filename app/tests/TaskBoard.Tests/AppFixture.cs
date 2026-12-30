using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Tests.AppFixture))]

namespace TaskBoard.Tests;

/// <summary>The application in Development, on a throwaway PostgreSQL that it migrates and seeds itself.</summary>
public class AppFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.6").Build();
    private WebApplicationFactory<Program> _app = null!;

    public async ValueTask InitializeAsync()
    {
        await _database.StartAsync();
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Development");
            b.UseSetting("ConnectionStrings:taskboard", _database.GetConnectionString());
        });
        _app.CreateClient().Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await _app.DisposeAsync();
        await _database.DisposeAsync();
    }

    public HttpClient Anonymous()
    {
        var client = _app.CreateClient(new() { AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(Csrf.Header, "1");
        return client;
    }

    public async Task<HttpClient> SignedInAs(string name)
    {
        var client = Anonymous();
        var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest($"{name}@example.test", "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

public static class Http
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<T> Read<T>(this Task<HttpResponseMessage> request)
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode} {text}");
        return JsonSerializer.Deserialize<T>(text, Json)!;
    }

    public static async Task Expect(this Task<HttpResponseMessage> request, HttpStatusCode status) =>
        Assert.Equal(status, (await request).StatusCode);
}
