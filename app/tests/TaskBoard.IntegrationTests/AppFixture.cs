using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using TaskBoard.Contracts;
using Testcontainers.PostgreSql;

namespace TaskBoard.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class AppCollection : ICollectionFixture<AppFixture>
{
    public const string Name = "app";
}

/// <summary>The real application against a throwaway PostgreSQL container.</summary>
public sealed class AppFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Password = "Passw0rd!";
    public const string Alice = "alice@example.test";
    public const string Bob = "bob@example.test";
    public const string Carol = "carol@example.test";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:18.6").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    public Task<HttpClient> SignInAsync(string email) => SignInExtensions.SignInAsync(this, email);

    /// <summary>A second application on its own empty database in the same server.</summary>
    public WebApplicationFactory<Program> WithEmptyDatabase(string environment)
    {
        var connection = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Database = $"db_{Guid.NewGuid():N}",
        };
        return WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("ConnectionStrings:taskboard", connection.ConnectionString);
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:taskboard", _postgres.GetConnectionString());
    }
}

public static class SignInExtensions
{
    public static async Task<HttpClient> SignInAsync(this WebApplicationFactory<Program> app, string email)
    {
        var client = app.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, AppFixture.Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
