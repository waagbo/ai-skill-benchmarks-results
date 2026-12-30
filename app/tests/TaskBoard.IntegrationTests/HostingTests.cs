using System.Net;

namespace TaskBoard.IntegrationTests;

public class HostingTests(PostgresServer postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/")]
    [InlineData("/boards/anything")]
    public async Task Serves_the_client_for_client_routes(string path)
    {
        await using var app = new AppFactory(postgres.NewDatabase());

        var response = await app.CreateClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("blazor.webassembly", await response.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Unknown_api_paths_are_not_found_rather_than_the_client()
    {
        await using var app = new AppFactory(postgres.NewDatabase());
        var client = await app.SignInAsync("alice@example.test");

        var response = await client.GetAsync("/api/nothing", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
