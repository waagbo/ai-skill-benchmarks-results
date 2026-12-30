using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>An open board asks by itself; that is not someone using it.</summary>
public sealed class BackgroundRequestTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private static async Task<T> WithSessionsAsync<T>(BoardApp app, Func<BoardDbContext, Task<T>> read)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<BoardDbContext>());
    }

    private static Task<int> LastUsedAsync(BoardApp app, DateTimeOffset at) =>
        WithSessionsAsync(app, db => db.Sessions.ExecuteUpdateAsync(set => set.SetProperty(s => s.LastSeenAt, at), Ct));

    private static Task<DateTimeOffset> LastSeenAsync(BoardApp app) =>
        WithSessionsAsync(app, db => db.Sessions.Select(s => s.LastSeenAt).SingleAsync(Ct));

    private static async Task<HttpStatusCode> AskAsync(HttpClient client, string url, bool background)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (background)
        {
            request.Headers.Add(ApiHeaders.Background, "1");
        }

        return (await client.SendAsync(request, Ct)).StatusCode;
    }

    [Fact]
    public async Task Requests_the_page_makes_by_itself_do_not_count_as_use()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = (await alice.RelaunchAsync()).Id;
        await LastUsedAsync(app, DateTimeOffset.UtcNow.AddHours(-7));
        var idleSince = await LastSeenAsync(app);

        foreach (var url in (string[])[$"/api/boards/{board}/revision", $"/api/boards/{board}"])
        {
            Assert.Equal(HttpStatusCode.OK, await AskAsync(alice, url, background: true));
        }

        Assert.Equal(idleSince, await LastSeenAsync(app));

        Assert.Equal(HttpStatusCode.OK, await AskAsync(alice, $"/api/boards/{board}", background: false));

        Assert.InRange(await LastSeenAsync(app), DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow.AddMinutes(1));
    }

    [Fact]
    public async Task A_session_that_has_been_idle_for_8_hours_is_over_for_them_too()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        var board = (await alice.RelaunchAsync()).Id;
        await LastUsedAsync(app, DateTimeOffset.UtcNow.AddHours(-8));

        Assert.Equal(HttpStatusCode.Unauthorized, await AskAsync(alice, $"/api/boards/{board}/revision", background: true));
    }
}
