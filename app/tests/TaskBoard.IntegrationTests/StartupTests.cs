using System.Net;

namespace TaskBoard.IntegrationTests;

public sealed class StartupTests(PostgresServer postgres)
{
    [Fact]
    public async Task App_reports_healthy_against_a_real_database()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());

        var response = await app.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
