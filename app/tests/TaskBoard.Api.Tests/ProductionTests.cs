using System.Net;
using System.Net.Http.Json;
using Aspire.Hosting.Testing;
using Npgsql;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

/// <summary>The server outside Development.</summary>
public class ProductionTests(TaskBoardApp app)
{
    [Theory]
    [InlineData("/")]
    [InlineData(ApiRoutes.Boards)]
    [InlineData(ApiRoutes.AntiforgeryToken)]
    public async Task Plain_http_is_refused(string path)
    {
        using var browser = app.NewBrowser(TaskBoardApp.ProductionWeb);

        var answer = await browser.GetAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Equal("HTTPS is required.", await answer.Content.ReadAsStringAsync(Browser.Cancel));
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        HeaderTests.AssertProtected(answer);
    }

    [Fact]
    public async Task Cookies_are_sent_over_https_only()
    {
        var proxy = new TlsProxy();
        using var browser = new Browser(app.App.GetEndpoint(TaskBoardApp.ProductionWeb, "http"), proxy);

        await browser.SignInAsync("alice@example.test");

        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(ApiRoutes.Boards)).StatusCode);
        Assert.Equal(
            ["taskboard.antiforgery", "taskboard.session"],
            proxy.SetCookies.Select(cookie => cookie.Split('=')[0]).Distinct().Order());
        Assert.All(proxy.SetCookies, cookie =>
        {
            Assert.Contains("; secure", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("; httponly", cookie, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("; samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task The_longest_name_is_a_setting()
    {
        using var browser = new Browser(app.App.GetEndpoint(TaskBoardApp.ProductionWeb, "http"), new TlsProxy());
        await browser.SignInAsync(await app.NewUserAsync());
        Task<HttpResponseMessage> CreateAsync(int length) => browser.PostAsync(
            ApiRoutes.Boards, new NewBoardRequest(Guid.NewGuid(), new string('x', length)));

        var refused = await CreateAsync(TaskBoardApp.ProductionNameLength + 1);
        var accepted = await CreateAsync(TaskBoardApp.ProductionNameLength);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal(
            "A name can have at most 12 characters.",
            (await refused.Content.ReadFromJsonAsync<ProblemDetails>(Browser.Cancel))!.Detail);
        Assert.Equal(HttpStatusCode.Created, accepted.StatusCode);
    }

    [Fact]
    public async Task The_longest_description_is_a_setting()
    {
        using var browser = new Browser(app.App.GetEndpoint(TaskBoardApp.ProductionWeb, "http"), new TlsProxy());
        await browser.SignInAsync(await app.NewUserAsync());
        var board = await BoardSteps.NewBoardAsync(browser);
        var list = await BoardSteps.NewListAsync(browser, board, "To do");
        var card = await BoardSteps.NewCardAsync(browser, board, list, "A card");
        Task<HttpResponseMessage> SaveAsync(int length) => BoardSteps.ChangeAsync(
            browser, HttpMethod.Put, ApiRoutes.Card(board, card),
            new SaveCardRequest(1, new(list, "A card", new string('x', length), null)));

        var refused = await SaveAsync(TaskBoardApp.ProductionDescriptionLength + 1);
        var accepted = await SaveAsync(TaskBoardApp.ProductionDescriptionLength);

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("A description can have at most 20 characters.", await BoardSteps.ReasonAsync(refused));
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
    }

    [Fact]
    public async Task Nothing_is_migrated_or_seeded_at_start()
    {
        using var browser = new Browser(app.App.GetEndpoint(TaskBoardApp.UnmigratedWeb, "http"), new TlsProxy());

        var answer = await browser.TrySignInAsync("alice@example.test", Browser.SeedPassword);

        // The server runs, and fails for want of a schema.
        Assert.Equal(HttpStatusCode.ServiceUnavailable, answer.StatusCode);
        HeaderTests.AssertProtected(answer);
        await HeaderTests.AssertNoInternalsAsync(answer);

        var connectionString = await app.App.GetConnectionStringAsync(TaskBoardApp.UnmigratedDatabase, Browser.Cancel);
        await using var database = new NpgsqlConnection(connectionString);
        await database.OpenAsync(Browser.Cancel);
        await using var count = new NpgsqlCommand(
            "select count(*) from information_schema.tables where table_schema = 'public'", database);
        Assert.Equal(0L, await count.ExecuteScalarAsync(Browser.Cancel));
    }
}
