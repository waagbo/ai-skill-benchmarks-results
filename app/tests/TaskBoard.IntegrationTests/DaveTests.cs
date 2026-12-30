using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>Dave is added to a Development database that already has data.</summary>
public sealed class DaveTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    // V1 data whose board is the one V1 seeded, as far as name and owner go.
    private async Task<string> V1DatabaseAsync()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await UpgradeTests.CreateV1DatabaseAsync(connectionString);
        await ExecuteAsync(connectionString, """UPDATE "Boards" SET "Name" = 'Website relaunch' WHERE "Name" = 'Kept board'""");
        return connectionString;
    }

    [Fact]
    public async Task A_v1_database_gets_dave_as_a_viewer_of_the_website_relaunch()
    {
        var connectionString = await V1DatabaseAsync();
        await using var app = new BoardApp(connectionString);

        var dave = await app.SignedInAsync(Clients.Dave);

        var board = await dave.RelaunchAsync();
        Assert.Equal(BoardRole.Viewer, board.Role);
        Assert.Equal(1, board.Revision); // adding him is a change to the board
        Assert.Equal(["Alice Berg:Owner", "Bob Lind:Editor", "Dave Holm:Viewer"], board.Members.Select(m => $"{m.Name}:{m.Role}"));
        Assert.All(board.Lists.SelectMany(l => l.Cards), c => Assert.Equal(0, c.CommentCount)); // no comments are added
    }

    [Theory]
    [InlineData("""DELETE FROM "BoardMembers" WHERE "UserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'dave@example.test')""", "")]
    [InlineData("""UPDATE "BoardMembers" SET "Role" = 'Editor' WHERE "UserId" = (SELECT "Id" FROM "AspNetUsers" WHERE "Email" = 'dave@example.test')""", "Editor")]
    public async Task A_restart_does_not_undo_what_the_owner_did(string change, string davesRole)
    {
        var connectionString = await V1DatabaseAsync();
        await StartAndStopAsync(connectionString);
        await ExecuteAsync(connectionString, change);

        await StartAndStopAsync(connectionString);

        Assert.Equal(davesRole, await DavesRolesAsync(connectionString));
        Assert.Equal(1, await DaveAccountsAsync(connectionString));
    }

    [Theory]
    // Deleted, or not the seeded board: renamed, or not Alice's.
    [InlineData("""UPDATE "Boards" SET "DeletedAt" = now() WHERE "Name" = 'Website relaunch'""")]
    [InlineData("""UPDATE "Boards" SET "Name" = 'Renamed' WHERE "Name" = 'Website relaunch'""")]
    [InlineData("""UPDATE "BoardMembers" SET "Role" = 'Member' WHERE "Role" = 'Owner' AND "BoardId" = 'b0000000-0000-0000-0000-000000000001'""")]
    // The seeded board is the first of that name: a later one does not stand in for it.
    [InlineData("""
        UPDATE "Boards" SET "DeletedAt" = now() WHERE "Name" = 'Website relaunch';
        INSERT INTO "Boards" ("Id", "Name", "CreatedAt") VALUES ('b0000000-0000-0000-0000-000000000009', 'Website relaunch', now());
        INSERT INTO "BoardMembers" ("BoardId", "UserId", "Role")
        VALUES ('b0000000-0000-0000-0000-000000000009', 'a0000000-0000-0000-0000-000000000001', 'Owner')
        """)]
    public async Task Without_the_seeded_board_there_is_no_dave_at_all(string change)
    {
        var connectionString = await V1DatabaseAsync();
        await ExecuteAsync(connectionString, change);

        await StartAndStopAsync(connectionString);

        Assert.Equal(0, await DaveAccountsAsync(connectionString));
    }

    [Fact]
    public async Task The_account_is_not_created_without_the_membership()
    {
        var connectionString = await V1DatabaseAsync();
        await ExecuteAsync(connectionString, """
            CREATE FUNCTION refuse() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'refused'; END $$;
            CREATE TRIGGER refuse BEFORE INSERT ON "BoardMembers" FOR EACH ROW EXECUTE FUNCTION refuse()
            """);

        await Assert.ThrowsAnyAsync<Exception>(() => StartAndStopAsync(connectionString));

        Assert.Equal(0, await DaveAccountsAsync(connectionString));
    }

    [Fact]
    public async Task Outside_development_nothing_is_added()
    {
        var connectionString = await V1DatabaseAsync();

        await StartAndStopAsync(connectionString, "Production");

        Assert.Equal(0, await DaveAccountsAsync(connectionString));
    }

    private static async Task StartAndStopAsync(string connectionString, string environment = "Development")
    {
        await using var app = new BoardApp(connectionString, environment);
        app.CreateClient().Dispose();
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }

    private static async Task<object?> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(Ct);
    }

    private static async Task<long> DaveAccountsAsync(string connectionString) =>
        (long)(await ScalarAsync(connectionString, """SELECT count(*) FROM "AspNetUsers" WHERE "Email" = 'dave@example.test'"""))!;

    private static async Task<string> DavesRolesAsync(string connectionString) =>
        (string)(await ScalarAsync(connectionString, """
            SELECT coalesce(string_agg(m."Role", ','), '') FROM "BoardMembers" m
            JOIN "AspNetUsers" u ON u."Id" = m."UserId" WHERE u."Email" = 'dave@example.test'
            """))!;
}
