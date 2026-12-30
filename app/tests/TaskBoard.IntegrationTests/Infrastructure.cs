using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using TaskBoard.IntegrationTests;
using TaskBoard.Shared;
using TaskBoard.Web.Data;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace TaskBoard.IntegrationTests;

/// <summary>One PostgreSQL 18 server for all tests; each test application gets its own database.</summary>
public sealed class PostgresServer : IAsyncLifetime
{
    // Each test database has a connection pool of its own, so the server is asked to take more connections than usual
    // and the pools to give theirs back soon. Without this, tests that run side by side use up all connections.
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:18.6")
        .WithCommand("-c", "max_connections=500")
        .Build();

    public string ConnectionString(string database) =>
        new Npgsql.NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = database,
            MaxPoolSize = 10,
            ConnectionIdleLifetime = 2,
            ConnectionPruningInterval = 1,
        }.ConnectionString;

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>The application with its real database. Tests use it through HTTP, like the browser does.</summary>
public sealed class TestApp : WebApplicationFactory<Program>
{
    public const string Password = "Passw0rd!";

    private readonly string _connectionString;
    private readonly Dictionary<string, string?> _settings;
    private readonly string _environment;

    public TestApp(PostgresServer server, string environment = "Testing", Dictionary<string, string?>? settings = null)
        : this(server.ConnectionString($"test_{Guid.NewGuid():N}"), environment, settings)
    {
    }

    public TestApp(string connectionString, string environment = "Testing", Dictionary<string, string?>? settings = null)
    {
        _connectionString = connectionString;
        _environment = environment;
        _settings = settings ?? [];
    }

    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.UtcNow);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        using var connection = new Npgsql.NpgsqlConnection(_connectionString);
        Npgsql.NpgsqlConnection.ClearPool(connection);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environment);
        builder.UseSetting("ConnectionStrings:taskboard", _connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(Clock)));
    }

    /// <summary>There is no self-registration, so tests create users the way a deployment would have to.</summary>
    public async Task<AppUser> CreateUserAsync(string email, string name)
    {
        await using var scope = Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { Id = Guid.NewGuid(), UserName = email, Email = email, Name = name };
        var result = await users.CreateAsync(user, Password);
        Assert.True(result.Succeeded, string.Join(" ", result.Errors.Select(e => e.Description)));
        return user;
    }

    public HttpClient Browser()
    {
        // HTTPS, because outside Development the sign-in cookie is only sent over HTTPS.
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Add(TaskBoard.Web.Security.WebSecurity.OwnPageHeader, "1");
        return client;
    }

    public async Task<HttpClient> SignedInAsync(string email)
    {
        var client = Browser();
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        response.EnsureSuccessStatusCode();
        return client;
    }
}
