using System.Net;
using Aspire.Hosting.Testing;

namespace TaskBoard.IntegrationTests;

public sealed class AppHostTests(AppFixture app)
{
    [Fact]
    public async Task The_web_server_that_AppHost_starts_serves_the_app_and_signs_a_seeded_user_in()
    {
        using var handler = new HttpClientHandler { UseProxy = false };
        using var browser = new Browser(new HttpClient(handler) { BaseAddress = app.App.GetEndpoint("web", "http") });
        var cancellation = TestContext.Current.CancellationToken;

        // "Running" comes before the server listens, so ask until it does.
        HttpResponseMessage? page = null;
        for (var attempt = 0; page is null; attempt++)
        {
            try
            {
                page = await browser.Http.GetAsync("", cancellation);
            }
            catch (HttpRequestException) when (attempt < 120)
            {
                await Task.Delay(500, cancellation);
            }
        }

        Assert.Contains("blazor.webassembly", await page.Content.ReadAsStringAsync(cancellation));
        Assert.Equal(HttpStatusCode.OK, (await browser.SignInAsync("alice@example.test")).StatusCode);
    }
}
