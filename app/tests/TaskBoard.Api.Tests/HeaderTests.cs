using System.Net;
using System.Text;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class HeaderTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("/")]
    [InlineData("/boards/anything")]
    [InlineData("/app.css")]
    [InlineData("/_framework/blazor.webassembly.js")]
    [InlineData("/no-such-file.js")]
    [InlineData("/health")]
    [InlineData(ApiRoutes.AntiforgeryToken)]
    [InlineData(ApiRoutes.Boards)]
    [InlineData("/api/no-such-thing")]
    public async Task Every_response_protects_its_reader(string path)
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("alice@example.test");

        var answer = await browser.GetAsync(path);

        AssertProtected(answer);
    }

    [Theory]
    [InlineData(ApiRoutes.Session)]
    [InlineData(ApiRoutes.Boards)]
    [InlineData(ApiRoutes.AntiforgeryToken)]
    public async Task Api_answers_are_not_cached(string path)
    {
        using var signedIn = app.NewBrowser();
        await signedIn.SignInAsync("alice@example.test");
        using var anonymous = app.NewBrowser();

        Assert.True((await signedIn.GetAsync(path)).Headers.CacheControl?.NoStore);
        Assert.True((await anonymous.GetAsync(path)).Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task A_request_the_server_cannot_read_is_answered_without_internals()
    {
        using var browser = app.NewBrowser();
        using var request = new HttpRequestMessage(HttpMethod.Post, ApiRoutes.SignIn)
        {
            Content = new StringContent("{not json", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(ApiRoutes.AntiforgeryHeader, await browser.TokenAsync());

        var answer = await browser.Http.SendAsync(request, Browser.Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        AssertProtected(answer);
        await AssertNoInternalsAsync(answer);
    }

    internal static void AssertProtected(HttpResponseMessage answer)
    {
        string Header(string name) => string.Join(",", answer.Headers.GetValues(name));

        Assert.Equal("nosniff", Header("X-Content-Type-Options"));
        Assert.Equal("DENY", Header("X-Frame-Options"));
        Assert.Equal("no-referrer", Header("Referrer-Policy"));
        var policy = Header("Content-Security-Policy");
        Assert.Contains("default-src 'self';", policy);
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval';", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
    }

    internal static async Task AssertNoInternalsAsync(HttpResponseMessage answer)
    {
        var body = await answer.Content.ReadAsStringAsync(Browser.Cancel);
        foreach (var secret in new[] { "Exception", " at ", ".cs:", "Npgsql", "Host=", "Password" })
        {
            Assert.DoesNotContain(secret, body);
        }
    }
}
