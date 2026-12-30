using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;
using Npgsql;
using TaskBoard.Contracts;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>A database as V1 left it, opened by this version.</summary>
public sealed class UpgradeTests(PostgresServer postgres)
{
    private const string LastV1Migration = "AddSessions";

    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    // Its board is not called "Website relaunch", so Development adds nothing of its own to it.
    private const string V1Rows = """
        INSERT INTO "AspNetUsers" ("Id", "DisplayName", "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
            "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed",
            "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
        VALUES
            ('a0000000-0000-0000-0000-000000000001', 'Alice Berg', 'alice@example.test', 'ALICE@EXAMPLE.TEST',
             'alice@example.test', 'ALICE@EXAMPLE.TEST', true, @hash, 'stamp-a', 'c-a', false, false, true, 0),
            ('a0000000-0000-0000-0000-000000000002', 'Bob Lind', 'bob@example.test', 'BOB@EXAMPLE.TEST',
             'bob@example.test', 'BOB@EXAMPLE.TEST', true, @hash, 'stamp-b', 'c-b', false, false, true, 0);
        INSERT INTO "Boards" ("Id", "Name", "CreatedAt", "DeletedAt") VALUES
            ('b0000000-0000-0000-0000-000000000001', 'Kept board', '2026-12-01Z', NULL),
            ('b0000000-0000-0000-0000-000000000002', 'Deleted board', '2026-12-02Z', '2026-12-03Z');
        INSERT INTO "BoardMembers" ("BoardId", "UserId", "Role") VALUES
            ('b0000000-0000-0000-0000-000000000001', 'a0000000-0000-0000-0000-000000000001', 'Owner'),
            ('b0000000-0000-0000-0000-000000000001', 'a0000000-0000-0000-0000-000000000002', 'Member'),
            ('b0000000-0000-0000-0000-000000000002', 'a0000000-0000-0000-0000-000000000002', 'Owner'),
            ('b0000000-0000-0000-0000-000000000002', 'a0000000-0000-0000-0000-000000000001', 'Member');
        INSERT INTO "Lists" ("Id", "BoardId", "Name", "Position", "RemovedAt") VALUES
            ('c0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'Doing', 0, NULL),
            ('c0000000-0000-0000-0000-000000000002', 'b0000000-0000-0000-0000-000000000001', 'Removed', 1, '2026-12-04Z');
        INSERT INTO "Cards" ("Id", "BoardId", "ListId", "Title", "Description", "DueDate", "Position", "Version", "ArchivedAt") VALUES
            ('d0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001',
             'c0000000-0000-0000-0000-000000000001', 'Open card', E'Two\nlines', '2026-12-30', 0, 3, NULL),
            ('d0000000-0000-0000-0000-000000000002', 'b0000000-0000-0000-0000-000000000001',
             'c0000000-0000-0000-0000-000000000002', 'Archived card', '', NULL, 0, 2, '2026-12-05Z');
        INSERT INTO "Labels" ("Id", "BoardId", "Name", "NormalizedName", "Color") VALUES
            ('e0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'Design', 'DESIGN', 'Amber');
        INSERT INTO "CardLabel" ("CardId", "LabelId", "Position") VALUES
            ('d0000000-0000-0000-0000-000000000001', 'e0000000-0000-0000-0000-000000000001', 0);
        INSERT INTO "CardAssignee" ("CardId", "UserId", "Position") VALUES
            ('d0000000-0000-0000-0000-000000000001', 'a0000000-0000-0000-0000-000000000002', 0);
        INSERT INTO "ChecklistItem" ("Id", "CardId", "Text", "Done", "Position") VALUES
            ('f0000000-0000-0000-0000-000000000001', 'd0000000-0000-0000-0000-000000000001', 'First step', true, 0);
        INSERT INTO "Sessions" ("Id", "Ticket", "CreatedAt", "LastSeenAt") VALUES
            ('session-of-v1', '\x0102', now(), now());
        """;

    [Fact]
    public async Task A_v1_database_keeps_everything_and_members_become_editors()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await CreateV1DatabaseAsync(connectionString);
        var columns = await ColumnsAsync(connectionString);
        var before = await RowsAsync(connectionString, columns);

        await using var app = new BoardApp(connectionString);
        app.CreateClient().Dispose(); // starts the app, which upgrades the database
        var after = await RowsAsync(connectionString, columns);

        var expected = before.ToDictionary(
            table => table.Key,
            table => table.Value.Select(row => row.Replace("\"Role\":\"Member\"", "\"Role\":\"Editor\"")).Order().ToArray());
        Assert.Equivalent(expected, after, strict: true);

        var alice = await app.SignedInAsync(Clients.Alice);
        var board = await alice.BoardAsync(Guid.Parse("b0000000-0000-0000-0000-000000000001"));
        Assert.Equal(["Alice Berg:Owner", "Bob Lind:Editor"], board.Members.Select(m => $"{m.Name}:{m.Role}"));
        Assert.Equal("Open card", Assert.Single(Assert.Single(board.Lists).Cards).Title);
    }

    [Fact]
    public async Task A_second_start_changes_nothing()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await CreateV1DatabaseAsync(connectionString);
        await using (var first = new BoardApp(connectionString))
        {
            first.CreateClient();
        }

        var columns = await ColumnsAsync(connectionString);
        var upgraded = await RowsAsync(connectionString, columns);
        await using var second = new BoardApp(connectionString);
        second.CreateClient();

        Assert.Equivalent(upgraded, await RowsAsync(connectionString, columns), strict: true);
    }

    internal static async Task CreateV1DatabaseAsync(string connectionString)
    {
        var options = new DbContextOptionsBuilder<BoardDbContext>().UseNpgsql(connectionString).Options;
        await using var db = new BoardDbContext(options);
        await db.Database.GetService<IMigrator>().MigrateAsync(LastV1Migration, Ct);

        // Hashed the way V1 did it, so that signing in has nothing to rewrite.
        var hasher = new PasswordHasher<AppUser>(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));
        var hash = hasher.HashPassword(null!, Clients.Password);
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var insert = new NpgsqlCommand(V1Rows, connection);
        insert.Parameters.AddWithValue("hash", hash);
        await insert.ExecuteNonQueryAsync(Ct);
    }

    /// <summary>Every table and column there is at this moment.</summary>
    private static async Task<Dictionary<string, string[]>> ColumnsAsync(string connectionString)
    {
        var found = await QueryAsync(connectionString, """
            SELECT table_name || '.' || column_name FROM information_schema.columns
            WHERE table_schema = 'public' AND table_name <> '__EFMigrationsHistory'
            """);
        return found.Select(name => name.Split('.')).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.Select(p => p[1]).ToArray());
    }

    /// <summary>The rows of those tables, limited to those columns, as JSON.</summary>
    private static async Task<Dictionary<string, string[]>> RowsAsync(string connectionString, Dictionary<string, string[]> columns)
    {
        var rows = new Dictionary<string, string[]>();
        foreach (var (table, names) in columns)
        {
            var list = string.Join(", ", names.Select(n => $"\"{n}\""));
            var found = await QueryAsync(connectionString, $"SELECT row_to_json(t)::text FROM (SELECT {list} FROM \"{table}\") t");
            rows[table] = [.. found.Order()];
        }

        return rows;
    }

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var values = new List<string>();
        while (await reader.ReadAsync(Ct))
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }
}
