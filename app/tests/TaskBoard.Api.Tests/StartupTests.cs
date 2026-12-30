using System.Net;
using Microsoft.AspNetCore.Hosting;
using Npgsql;

namespace TaskBoard.Api.Tests;

public sealed class StartupTests(AppFactory app)
{
    [Fact]
    public async Task A_second_start_works_against_the_data_from_the_first()
    {
        var email = await app.CreateUserAsync();
        await using var secondStart = app.WithWebHostBuilder(_ => { });

        await secondStart.SignedInClientAsync(email);
        await secondStart.SignedInClientAsync("alice@example.test");
    }

    [Fact]
    public async Task Outside_Development_an_empty_database_is_not_seeded()
    {
        var emptyDatabase = new NpgsqlConnectionStringBuilder(app.ConnectionString) { Database = "production" };
        await using var production = app.WithWebHostBuilder(builder => builder
            .UseEnvironment("Production")
            .UseSetting("ConnectionStrings:taskboard", emptyDatabase.ConnectionString));

        var response = await production.CreateClient().SignInAsync("alice@example.test", ClientExtensions.SeedPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
