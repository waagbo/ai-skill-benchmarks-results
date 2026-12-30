using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

namespace TaskBoard.Tests;

/// <summary>The real application on a real, throw-away PostgreSQL, seeded as in Development.</summary>
public sealed class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:18.6").Build();

    public async Task InitializeAsync() => await _database.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _database.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _database.GetConnectionString());
    }

    public HttpClient Anonymous()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(CsrfHeader.Name, CsrfHeader.Value);
        return client;
    }

    public async Task<HttpClient> SignedInAsync(string email)
    {
        var client = Anonymous();
        using var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest(email, "Passw0rd!"));
        response.EnsureSuccessStatusCode();
        return client;
    }
}

[CollectionDefinition(Name)]
public sealed class AppCollection : ICollectionFixture<AppFixture>
{
    public const string Name = "app";
}
