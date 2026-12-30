namespace TaskBoard.IntegrationTests;

public sealed class StartupTests(AppFixture app)
{
    [Fact]
    public async Task Serves_the_client_page()
    {
        using var client = new HttpClient { BaseAddress = app.BaseAddress };

        var html = await client.GetStringAsync("/", TestContext.Current.CancellationToken);

        Assert.Contains("_framework/blazor.webassembly", html);
    }
}
