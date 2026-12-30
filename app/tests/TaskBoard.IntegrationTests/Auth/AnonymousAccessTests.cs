using System.Net;
using TaskBoard.IntegrationTests.Support;

namespace TaskBoard.IntegrationTests.Auth;

public class AnonymousAccessTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Theory]
    [InlineData("/api/boards")]
    [InlineData("/api/boards/0193d3c4-0000-7000-8000-000000000000")]
    [InlineData("/api/auth/me")]
    [InlineData("/api/no-such-thing")]
    public async Task The_api_refuses(string path)
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // Health and diagnostic paths are in the list: none of them may answer a visitor.
    [Theory]
    [InlineData("/")]
    [InlineData("/boards/0193d3c4-0000-7000-8000-000000000000")]
    [InlineData("/no-such-page")]
    [InlineData("/health")]
    [InlineData("/alive")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/_framework/debug")]
    public async Task Other_pages_lead_to_the_sign_in_page(string path)
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.GetAsync(path);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/login", new Uri(app.BaseAddress, response.Headers.Location!).AbsolutePath);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/_framework/blazor.webassembly.js")]
    [InlineData("/css/app.css")]
    [InlineData("/js/fluent-fixes.js")]
    public async Task The_sign_in_page_and_what_it_loads_are_available(string path)
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/")]
    [InlineData("/api/auth/me")]
    [InlineData("/_framework/blazor.webassembly.js")]
    public async Task Responses_carry_security_headers(string path)
    {
        using var visitor = app.NewBrowser();

        using var response = await visitor.GetAsync(path);

        Assert.Equal(
            "default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; " +
            "base-uri 'self'; frame-ancestors 'none'; form-action 'self'",
            Header("Content-Security-Policy"));
        Assert.Equal("nosniff", Header("X-Content-Type-Options"));
        Assert.Equal("DENY", Header("X-Frame-Options"));
        Assert.Equal("no-referrer", Header("Referrer-Policy"));
        Assert.Equal("same-origin", Header("Cross-Origin-Opener-Policy"));
        Assert.Equal("same-origin", Header("Cross-Origin-Resource-Policy"));
        Assert.Equal("camera=(), geolocation=(), microphone=()", Header("Permissions-Policy"));

        string Header(string name) =>
            response.Headers.TryGetValues(name, out var values) ? Assert.Single(values) : "(missing)";
    }

    [Fact]
    public async Task Answers_from_the_api_are_not_to_be_cached()
    {
        using var alice = await app.SignedInAsync(SeedUsers.Alice);

        using var response = await alice.GetAsync(ApiRoutes.Boards);

        Assert.True(response.Headers.CacheControl?.NoStore);
    }
}
