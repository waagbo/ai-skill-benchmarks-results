using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class WebSecurityTests(PostgresServer postgres)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private static string Header(HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(name, out var values) ? string.Join(",", values) : "";

    [Theory]
    [InlineData("/")]
    [InlineData("/boards/some-board")]
    [InlineData("/api/auth/me")]
    public async Task Every_answer_allows_only_the_apps_own_scripts_and_no_framing(string path)
    {
        await using var app = new TestApp(postgres, "Development");

        var response = await app.Browser().GetAsync(path, Cancel);

        var policy = Header(response, "Content-Security-Policy").Split("; ");
        Assert.Contains("default-src 'self'", policy);
        // WebAssembly needs 'wasm-unsafe-eval'; it does not allow eval or inline scripts.
        Assert.Contains("script-src 'self' 'wasm-unsafe-eval'", policy);
        Assert.Contains("frame-ancestors 'none'", policy);
        Assert.Contains("object-src 'none'", policy);
        Assert.Equal("nosniff", Header(response, "X-Content-Type-Options"));
        Assert.Equal("no-referrer", Header(response, "Referrer-Policy"));
    }

    [Fact]
    public async Task The_client_is_served_on_its_own_addresses_and_unknown_api_addresses_are_not_found()
    {
        await using var app = new TestApp(postgres, "Development");

        var page = await app.Browser().GetAsync("/boards/some-board", Cancel);
        var unknown = await app.Browser().GetAsync("/api/nothing", Cancel);

        Assert.Equal("text/html", page.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Theory]
    [InlineData("Testing", "{}")]
    [InlineData("Development", "{}")]
    [InlineData("Development", "not json")]
    public async Task A_request_that_cannot_be_read_is_refused_without_details(string environment, string body)
    {
        await using var app = new TestApp(postgres, environment);
        await app.CreateUserAsync("erin@example.test", "Erin Ek");
        var erin = await app.SignedInAsync("erin@example.test");

        var response = await erin.PostAsync("/api/boards", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain("Exception", await response.Content.ReadAsStringAsync(Cancel));
    }

    [Fact]
    public async Task Data_answers_are_not_cached()
    {
        await using var app = new TestApp(postgres);
        await app.CreateUserAsync("alice@example.test", "Alice Berg");
        var alice = await app.SignedInAsync("alice@example.test");

        var me = await alice.GetAsync("/api/auth/me", Cancel);

        Assert.Equal("no-store", Header(me, "Cache-Control"));
    }

    [Fact]
    public async Task A_change_that_another_site_could_send_is_refused()
    {
        await using var app = new TestApp(postgres);
        await app.CreateUserAsync("alice@example.test", "Alice Berg");
        var forger = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        // Without the header that only the app's own pages can add.
        var response = await forger.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", TestApp.Password), Cancel);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task Outside_development_browsers_are_told_to_use_HTTPS_only()
    {
        await using var app = new TestApp(postgres);
        var client = app.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://board.example.test") });

        var response = await client.GetAsync("/api/auth/me", Cancel);

        Assert.StartsWith("max-age=", Header(response, "Strict-Transport-Security"));
    }
}
