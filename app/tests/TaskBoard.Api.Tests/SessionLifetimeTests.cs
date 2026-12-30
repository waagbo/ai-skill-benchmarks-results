using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using TaskBoard.Shared.Api;

namespace TaskBoard.Api.Tests;

public class SessionLifetimeTests(TaskBoardApp app)
{
    [Fact]
    public async Task A_session_ends_when_it_is_not_used_and_each_use_moves_its_end()
    {
        using var browser = app.NewBrowser();
        await browser.SignInAsync("carol@example.test");

        // As if the 14 days were nearly over, then used.
        await SetEndOfCarolsSessionsAsync("2 seconds");
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);
        await Task.Delay(TimeSpan.FromSeconds(3), Browser.Cancel);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);

        // As if they were over.
        await SetEndOfCarolsSessionsAsync("-1 second");
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync(ApiRoutes.Session)).StatusCode);
    }

    [Fact]
    public async Task A_session_lasts_14_days_from_its_last_use()
    {
        using var browser = app.NewBrowser();
        await app.SqlAsync($"""delete from "Sessions" where "UserId" = {CarolsId}""");
        await browser.SignInAsync("carol@example.test");
        var days = await app.SqlAsync(
            $"""
            select extract(epoch from "ExpiresAt" - now())::float8 / 86400 from "Sessions" where "UserId" = {CarolsId}
            """);
        Assert.InRange((double)days!, 13.99, 14.001);

        // A later use gives the browser a cookie that lasts 14 days from then.
        await Task.Delay(TaskBoardApp.RenewAfter + TimeSpan.FromSeconds(1), Browser.Cancel);
        var answer = await browser.GetAsync(ApiRoutes.Session);
        var cookie = answer.Headers.GetValues("Set-Cookie").Single(value => value.StartsWith("taskboard.session="));
        var expires = DateTimeOffset.Parse(
            Regex.Match(cookie, "expires=([^;]+)", RegexOptions.IgnoreCase).Groups[1].Value,
            CultureInfo.InvariantCulture);
        Assert.InRange((expires - DateTimeOffset.UtcNow).TotalDays, 13.99, 14.001);
    }

    private const string CarolsId = """(select "Id" from "AspNetUsers" where "Email" = 'carol@example.test')""";

    /// <summary>Stands for the passing of time, which a test cannot wait for.</summary>
    private async Task SetEndOfCarolsSessionsAsync(string fromNow) => await app.SqlAsync(
        $"""update "Sessions" set "ExpiresAt" = now() + interval '{fromNow}' where "UserId" = {CarolsId}""");
}
