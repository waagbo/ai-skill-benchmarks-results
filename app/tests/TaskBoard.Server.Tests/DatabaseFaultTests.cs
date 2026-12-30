using System.Net;
using System.Net.Sockets;
using Npgsql;
using TaskBoard.Shared;
using Testcontainers.PostgreSql;

namespace TaskBoard.Server.Tests;

/// <summary>A PostgreSQL server of its own, on a fixed port, so that it can be stopped and started again.</summary>
public class DatabaseFaultTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:16").WithPortBinding(FreePort(), 5432).Build();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync() => await _database.DisposeAsync();

    private static CancellationToken Cancel => TestContext.Current.CancellationToken;

    [Fact]
    public async Task At_start_the_application_waits_for_the_database()
    {
        await _database.StartAsync(Cancel);
        var connectionString = _database.GetConnectionString();
        await _database.StopAsync(Cancel);
        await using var app = new TestApp(connectionString);

        var signIn = Task.Run(() => app.SignedIn(), Cancel);
        await Task.Delay(TimeSpan.FromSeconds(3), Cancel);
        Assert.False(signIn.IsCompleted);
        await _database.StartAsync(Cancel);

        await signIn.WaitAsync(TimeSpan.FromSeconds(40), Cancel);
    }

    [Fact]
    public async Task During_an_outage_requests_fail_with_a_message_and_afterwards_work_again()
    {
        await _database.StartAsync(Cancel);
        await using var app = new TestApp(_database.GetConnectionString());
        var alice = await app.SignedIn();
        var board = (await alice.Get("/api/boards").Read<List<BoardSummaryDto>>()).Single();

        await _database.StopAsync(Cancel);

        var read = await alice.Get("/api/boards").Refused(HttpStatusCode.ServiceUnavailable);
        await alice.Post($"/api/boards/{board.Id}/lists", new NameRequest("Lost")).Refused(HttpStatusCode.ServiceUnavailable);
        await app.NewBrowser().SignIn("alice@example.test", "Passw0rd!").Refused(HttpStatusCode.ServiceUnavailable);
        Assert.Equal("The database cannot be reached. Try again.", read);
        // A reload still gets the application, which then says what is wrong and offers to try again.
        foreach (var address in new[] { "/", $"/boards/{board.Id}" })
        {
            var page = await alice.Get(address);
            Assert.Equal((HttpStatusCode.OK, "text/html"), (page.StatusCode, page.Content.Headers.ContentType?.MediaType));
        }

        await _database.StartAsync(Cancel);

        var after = await alice.Get($"/api/boards/{board.Id}").Read<BoardDto>();
        Assert.DoesNotContain(after.Lists, l => l.Name == "Lost");
        await alice.Post($"/api/boards/{board.Id}/lists", new NameRequest("Kept")).Read<object>();
    }

    /// <summary>Makes the database do something in the middle of a save: after the card, before its new item.</summary>
    private static async Task WhenAnItemIsAdded(string connectionString, string statement)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Cancel);
        await using var command = new NpgsqlCommand(
            $"""
            CREATE FUNCTION fault() RETURNS trigger LANGUAGE plpgsql AS 'BEGIN PERFORM {statement}; RETURN NEW; END';
            CREATE TRIGGER fault BEFORE INSERT ON "ChecklistItem" FOR EACH ROW EXECUTE FUNCTION fault();
            """, connection);
        await command.ExecuteNonQueryAsync(Cancel);
    }

    [Theory]
    [InlineData("pg_terminate_backend(pg_backend_pid())")]
    [InlineData("pg_sleep(60)")]
    public async Task A_database_that_drops_or_stops_answering_during_a_save_leaves_nothing_half_saved(string fault)
    {
        await _database.StartAsync(Cancel);
        // Two seconds instead of thirty before a silent database counts as unreachable.
        var connectionString = _database.GetConnectionString() + ";Command Timeout=2";
        await using var app = new TestApp(connectionString);
        var alice = await app.SignedIn();
        var board = (await alice.Get("/api/boards").Read<List<BoardSummaryDto>>()).Single();
        var url = $"/api/boards/{board.Id}";
        var summary = (await alice.Get(url).Read<BoardDto>()).Lists[0].Cards[0];
        var card = await alice.Get($"{url}/cards/{summary.Id}").Read<CardDto>();
        await WhenAnItemIsAdded(connectionString, fault);

        await alice.Put($"{url}/cards/{card.Id}", new SaveCardRequest(
                card.Version, card.ListId, "Half saved", "", null, [], [], [new(null, "New item", false)]))
            .Refused(HttpStatusCode.ServiceUnavailable);

        var after = await alice.Get($"{url}/cards/{card.Id}").Read<CardDto>();
        Assert.Equal((card.Title, card.Version), (after.Title, after.Version));
        Assert.Equal(card.LabelIds, after.LabelIds);
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
