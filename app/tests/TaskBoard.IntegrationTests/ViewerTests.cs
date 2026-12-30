using System.Net;
using System.Net.Http.Json;
using Npgsql;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

public sealed class ViewerTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_viewer_reads_cards_but_cannot_change_them()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        var alice = await app.SignedInAsync(Clients.Alice);
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var bob = await app.SignedInAsync(Clients.Bob);
        var before = await alice.RelaunchAsync();
        var list = before.List("Review");
        var card = await bob.CardAsync(list.Cards[0].Id);
        var other = before.List("Backlog").Cards[0];
        (await alice.PostAsJsonAsync($"/api/cards/{other.Id}/archive", new CardVersionRequest(other.Version), Ct)).EnsureSuccessStatusCode();
        before = await alice.RelaunchAsync();

        HttpResponseMessage[] responses =
        [
            await bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("x"), Ct),
            await bob.SaveAsync(card.Id, card.Unchanged() with { Title = "x" }),
            await bob.PostAsJsonAsync($"/api/cards/{card.Id}/move", new MoveCardRequest(card.Version, before.List("Done").Id, null), Ct),
            await bob.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new CardVersionRequest(card.Version), Ct),
            await bob.PostAsJsonAsync($"/api/cards/{other.Id}/restore", new CardVersionRequest(other.Version + 1), Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
        Assert.Equivalent(before with { Role = BoardRole.Owner }, await alice.RelaunchAsync(), strict: true);
    }

    [Fact]
    public async Task A_viewer_is_refused_before_the_input_or_version_is_looked_at()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        await app.SetRoleAsync(Clients.Bob, BoardRole.Viewer);
        var bob = await app.SignedInAsync(Clients.Bob);
        var list = (await bob.RelaunchAsync()).List("Review");
        var card = await bob.CardAsync(list.Cards[0].Id);

        HttpResponseMessage[] responses =
        [
            await bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest(""), Ct),
            await bob.SaveAsync(card.Id, card.Unchanged() with { Title = "" }),
            await bob.PostAsJsonAsync($"/api/cards/{card.Id}/archive", new CardVersionRequest(card.Version - 1), Ct),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode));
    }

    /// <summary>A change waiting for its turn sees the role as it is when the turn comes.</summary>
    [Fact]
    public async Task The_role_is_read_when_the_change_is_made()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using var app = new BoardApp(connectionString);
        var bob = await app.SignedInAsync(Clients.Bob);
        var list = (await bob.RelaunchAsync()).List("Review");

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var turn = await connection.BeginTransactionAsync(Ct);
        await ExecuteAsync(connection, """SELECT 1 FROM "Boards" FOR UPDATE""");

        var adding = bob.PostAsJsonAsync($"/api/lists/{list.Id}/cards", new AddCardRequest("Too late"), Ct);
        await using var watcher = new NpgsqlConnection(connectionString);
        await watcher.OpenAsync(Ct);
        var waited = DateTime.UtcNow;
        while ((long)(await ScalarAsync(watcher, "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'"))! == 0)
        {
            Assert.True(DateTime.UtcNow - waited < TimeSpan.FromSeconds(10), "The change never waited for the board.");
            await Task.Delay(20, Ct);
        }

        await ExecuteAsync(connection, """UPDATE "BoardMembers" SET "Role" = 'Viewer' WHERE "Role" = 'Editor'""");
        await turn.CommitAsync(Ct);

        Assert.Equal(HttpStatusCode.Forbidden, (await adding).StatusCode);
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task<object?> ScalarAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(Ct);
    }
}
