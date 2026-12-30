using System.Net;

namespace TaskBoard.Api.Tests;

public sealed class AccessTests(AppFactory app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/session")]
    [InlineData("POST", "/api/session/sign-out")]
    [InlineData("GET", "/api/boards")]
    [InlineData("POST", "/api/boards")]
    [InlineData("GET", "/api/boards/00000000-0000-0000-0000-000000000001")]
    [InlineData("GET", "/api/no-such-thing")]
    [InlineData("DELETE", "/api/no-such-thing")]
    public async Task Without_a_session_the_api_answers_not_signed_in(string method, string path)
    {
        var client = app.CreateClient();
        await client.UseFreshAntiforgeryTokenAsync();

        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/swagger/v1/swagger.json")]
    public async Task There_are_no_anonymous_health_or_api_description_endpoints(string path)
    {
        var response = await app.CreateClient().GetAsync(path, Ct);

        // An address that looks like a page gets the client, which sends the visitor to sign-in.
        var isClient = response.Content.Headers.ContentType?.MediaType == "text/html";
        Assert.True(isClient || response.StatusCode == HttpStatusCode.Unauthorized, $"{path}: {response.StatusCode}");
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/login")]
    [InlineData("/boards/anything")]
    [InlineData("/css/app.css")]
    public async Task The_clients_own_files_are_reachable_without_a_session(string path)
    {
        var response = await app.CreateClient().GetAsync(path, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/api/session")]
    public async Task Responses_carry_the_security_headers(string path)
    {
        var response = await app.CreateClient().GetAsync(path, Ct);

        var policy = Assert.Single(response.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval';", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(response.Headers.GetValues("X-Frame-Options")));
    }
}
