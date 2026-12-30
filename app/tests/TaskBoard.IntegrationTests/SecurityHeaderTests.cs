using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;

namespace TaskBoard.IntegrationTests;

public sealed class SecurityHeaderTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData("boards/0")]
    [InlineData("css/app.css")]
    [InlineData("api/auth/me")]
    [InlineData("api/auth/antiforgery")]
    [InlineData("missing.txt")]
    public async Task Every_answer_protects_its_reader(string path)
    {
        using var http = app.Server.CreateClient();

        var response = await http.GetAsync(path, Cancellation);

        var policy = response.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("default-src 'self'", policy);
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval';", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        if (path.StartsWith("api/"))
        {
            Assert.True(response.Headers.CacheControl!.NoStore);
        }
    }

    [Fact]
    public async Task Outside_Development_the_app_is_served_over_HTTPS_and_says_to_keep_it_so()
    {
        await using var server = new WebServer(
            app.ConnectionString, builder => builder.UseSetting("https_port", "443"), "Production");
        using var plain = server.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://tasks.example.test"), AllowAutoRedirect = false,
        });
        using var secure = server.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://tasks.example.test"),
        });

        var redirected = await plain.GetAsync("", Cancellation);
        var answered = await secure.GetAsync("api/auth/antiforgery", Cancellation);

        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirected.StatusCode);
        Assert.Equal("https://tasks.example.test/", redirected.Headers.Location!.ToString());
        Assert.True(answered.Headers.Contains("Strict-Transport-Security"));
    }
}
