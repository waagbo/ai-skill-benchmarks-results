using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using Npgsql;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class DataFaultTests(PostgresServer postgres)
{
    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    private async Task<(FaultyNetwork Network, TestApp App, HttpClient Alice)> AppBehindFaultyNetworkAsync()
    {
        var network = new FaultyNetwork(postgres.ConnectionString($"test_{Guid.NewGuid():N}"));
        var app = new TestApp(network.ConnectionString, "Development");
        await app.CreateUserAsync("erin@example.test", "Erin Ek");
        return (network, app, await app.SignedInAsync("erin@example.test"));
    }

    [Fact]
    public async Task While_the_database_is_down_requests_say_so_and_afterwards_all_works_without_a_restart()
    {
        var (network, app, erin) = await AppBehindFaultyNetworkAsync();
        await using var _ = network;
        await using var __ = app;
        await erin.CreateBoardAsync("Before");

        network.Down();
        var read = await erin.GetAsync("/api/boards", Cancel);
        var write = await erin.PostAsync("/api/boards", new CreateBoardRequest(Guid.NewGuid(), "During"));
        var signIn = await app.Browser().PostAsJsonAsync("/api/auth/login", new LoginRequest("erin@example.test", TestApp.Password), Cancel);
        var page = await erin.GetAsync("/", Cancel);

        await read.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "unavailable");
        await write.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "unavailable");
        await signIn.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "unavailable");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);

        network.Up();

        Assert.Equal("Before", Assert.Single((await erin.OverviewAsync()).Boards).Name);
    }

    [Fact]
    public async Task A_database_that_never_answers_is_given_up_on_before_the_client_stops_waiting()
    {
        var (network, app, erin) = await AppBehindFaultyNetworkAsync();
        await using var _ = network;
        await using var __ = app;

        network.Silent();
        var watch = Stopwatch.StartNew();
        var response = await erin.GetAsync("/api/boards", Cancel);

        await response.AssertRefusedAsync(HttpStatusCode.ServiceUnavailable, "unavailable");
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(9.5));
        network.Up();
        Assert.Empty((await erin.OverviewAsync()).Boards);
    }

    [Fact]
    public async Task The_application_waits_for_the_database_before_it_serves_requests()
    {
        await using var network = new FaultyNetwork(postgres.ConnectionString($"test_{Guid.NewGuid():N}"));
        network.Down();
        await using var app = new TestApp(network.ConnectionString, "Development");

        var start = Task.Run(app.Browser, Cancel);
        await Task.Delay(TimeSpan.FromSeconds(3), Cancel);
        Assert.False(start.IsCompleted);

        network.Up();

        var browser = await start.WaitAsync(TimeSpan.FromSeconds(30), Cancel);
        Assert.Equal(HttpStatusCode.Unauthorized, (await browser.GetAsync("/api/auth/me", Cancel)).StatusCode);
    }

    [Fact]
    public async Task A_save_that_fails_half_way_changes_nothing()
    {
        var database = postgres.ConnectionString($"test_{Guid.NewGuid():N}");
        await using var app = new TestApp(database);
        await app.CreateUserAsync("erin@example.test", "Erin Ek");
        var erin = await app.SignedInAsync("erin@example.test");
        var board = await erin.CreateBoardAsync();
        var (list, card) = (Guid.NewGuid(), Guid.NewGuid());
        await (await erin.PostAsync($"/api/boards/{board}/lists", new CreateListRequest(list, "Backlog"))).AssertDoneAsync();
        await (await erin.PostAsync($"/api/boards/{board}/lists/{list}/cards", new CreateCardRequest(card, "Before"))).AssertDoneAsync();
        await using (var connection = new NpgsqlConnection(database))
        {
            await connection.OpenAsync(Cancel);
            // Makes the database fail on the second item, after the card and the first item were written.
            await using var command = new NpgsqlCommand("""
                CREATE FUNCTION fail() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'disk full'; END $$;
                CREATE TRIGGER fail BEFORE INSERT ON "ChecklistItems" FOR EACH ROW WHEN (NEW."Text" = 'boom') EXECUTE FUNCTION fail();
                """, connection);
            await command.ExecuteNonQueryAsync(Cancel);
        }

        var response = await erin.PutAsync($"/api/boards/{board}/cards/{card}", new UpdateCardRequest(
            Guid.NewGuid(), 0, "After", "", list, null, [], [], [new(Guid.NewGuid(), "fine", false), new(Guid.NewGuid(), "boom", false)]));

        await response.AssertRefusedAsync(HttpStatusCode.InternalServerError, "failed");
        var saved = (await erin.BoardAsync(board)).Lists[0].Cards[0];
        Assert.Equal(("Before", 0, 0), (saved.Title, saved.Checklist.Count, saved.Version));
    }

    [Fact]
    public async Task Removed_things_are_only_marked_as_removed()
    {
        var database = postgres.ConnectionString($"test_{Guid.NewGuid():N}");
        await using var app = new TestApp(database);
        await app.CreateUserAsync("erin@example.test", "Erin Ek");
        var erin = await app.SignedInAsync("erin@example.test");
        var board = await erin.CreateBoardAsync();
        var (list, card, empty) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        await (await erin.PostAsync($"/api/boards/{board}/lists", new CreateListRequest(list, "Backlog"))).AssertDoneAsync();
        await (await erin.PostAsync($"/api/boards/{board}/lists", new CreateListRequest(empty, "Empty"))).AssertDoneAsync();
        await (await erin.PostAsync($"/api/boards/{board}/lists/{list}/cards", new CreateCardRequest(card, "Card"))).AssertDoneAsync();
        var item = new ChecklistItemDto(Guid.NewGuid(), "Item", false);
        await (await erin.PutAsync($"/api/boards/{board}/cards/{card}", new UpdateCardRequest(Guid.NewGuid(), 0, "Card", "", list, null, [], [], [item]))).AssertDoneAsync();

        await (await erin.PutAsync($"/api/boards/{board}/cards/{card}", new UpdateCardRequest(Guid.NewGuid(), 1, "Card", "", list, null, [], [], []))).AssertDoneAsync();
        await (await erin.RemoveAsync($"/api/boards/{board}/cards/{card}")).AssertDoneAsync();
        await (await erin.RemoveAsync($"/api/boards/{board}/lists/{empty}")).AssertDoneAsync();
        await (await erin.RemoveAsync($"/api/boards/{board}")).AssertDoneAsync();

        // The API hides removed things, so this looks into the database.
        await using var connection = new NpgsqlConnection(database);
        await connection.OpenAsync(Cancel);
        await using var command = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM "Boards" WHERE "DeletedAt" IS NOT NULL),
                   (SELECT count(*) FROM "Lists" WHERE "RemovedAt" IS NOT NULL),
                   (SELECT count(*) FROM "Cards" WHERE "RemovedAt" IS NOT NULL),
                   (SELECT count(*) FROM "ChecklistItems" WHERE "RemovedAt" IS NOT NULL)
            """, connection);
        await using var reader = await command.ExecuteReaderAsync(Cancel);
        await reader.ReadAsync(Cancel);
        Assert.Equal((1L, 1L, 1L, 1L), (reader.GetInt64(0), reader.GetInt64(1), reader.GetInt64(2), reader.GetInt64(3)));
    }
}
