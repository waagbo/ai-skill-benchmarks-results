using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(TaskBoard.Api.Tests.AppFactory))]

namespace TaskBoard.Api.Tests;

/// <summary>
/// The web server, hosted in the test process against a throwaway PostgreSQL. One is shared by all tests,
/// so a test creates the data it changes and treats the seeded data as read-only.
/// </summary>
public sealed class AppFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:18.6").Build();

    public string ConnectionString => database.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await database.StartAsync();
        // Start the host now, so that migrating and seeding happen once, before any test runs.
        _ = Server;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder.UseSetting("ConnectionStrings:taskboard", ConnectionString);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
    }
}
