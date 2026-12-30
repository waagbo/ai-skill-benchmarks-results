using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>A database that the version before Editors and Viewers has filled, started with this one.</summary>
public sealed class UpgradeTests(PostgresServer postgres)
{
    private const string LastMigrationBefore = "20261228202727_Assignees";

    /// <summary>Something in every table of that version, hidden rows included. It has the one role "Member".</summary>
    private const string Data = """
        INSERT INTO "AspNetUsers" ("Id", "DisplayName", "UserName", "NormalizedUserName", "Email", "NormalizedEmail",
            "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "PhoneNumberConfirmed",
            "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
        SELECT id::uuid, name, email, upper(email), email, upper(email), false, {0}, 'stamp', 'stamp', false, false,
            true, 0
        FROM (VALUES ('a0000000-0000-0000-0000-000000000001', 'Olga', 'olga@example.test'),
            ('a0000000-0000-0000-0000-000000000002', 'Mats', 'mats@example.test')) AS users (id, name, email);
        INSERT INTO "Boards" ("Id", "Name", "DeletedAt") VALUES
            ('b0000000-0000-0000-0000-000000000001', 'Kept', NULL),
            ('b0000000-0000-0000-0000-000000000002', 'Deleted', '2026-12-01T10:00:00Z');
        INSERT INTO "Memberships" ("BoardId", "UserId", "Role")
        SELECT b."Id", u."Id", CASE u."DisplayName" WHEN 'Olga' THEN 'Owner' ELSE 'Member' END
        FROM "Boards" b CROSS JOIN "AspNetUsers" u;
        INSERT INTO "Lists" ("Id", "BoardId", "Name", "Position", "RemovedAt") VALUES
            ('c0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'To do', 1, NULL),
            ('c0000000-0000-0000-0000-000000000002', 'b0000000-0000-0000-0000-000000000001', 'Gone', 2,
                '2026-12-02T10:00:00Z');
        INSERT INTO "Cards" ("Id", "ListId", "Title", "Description", "DueDate", "Position", "Version", "ArchivedAt")
        VALUES
            ('d0000000-0000-0000-0000-000000000001', 'c0000000-0000-0000-0000-000000000001', 'On the board',
                'First line' || chr(10) || 'Second line', '2026-12-31', 1, 4, NULL),
            ('d0000000-0000-0000-0000-000000000002', 'c0000000-0000-0000-0000-000000000002', 'Archived', '', NULL, 1,
                2, '2026-12-02T09:00:00Z');
        INSERT INTO "ChecklistItems" ("Id", "CardId", "Text", "Done", "Position", "RemovedAt") VALUES
            ('e0000000-0000-0000-0000-000000000001', 'd0000000-0000-0000-0000-000000000001', 'Done one', true, 1, NULL),
            ('e0000000-0000-0000-0000-000000000002', 'd0000000-0000-0000-0000-000000000001', 'Removed', false, 2,
                '2026-12-03T10:00:00Z');
        INSERT INTO "Labels" ("Id", "BoardId", "Name", "NormalizedName", "Color") VALUES
            ('f0000000-0000-0000-0000-000000000001', 'b0000000-0000-0000-0000-000000000001', 'Design', 'DESIGN',
                'Orange');
        INSERT INTO "CardLabels" ("CardId", "LabelId", "Position") VALUES
            ('d0000000-0000-0000-0000-000000000001', 'f0000000-0000-0000-0000-000000000001', 0);
        INSERT INTO "Assignees" ("CardId", "UserId", "BoardId")
        SELECT c."Id", u."Id", 'b0000000-0000-0000-0000-000000000001' FROM "Cards" c CROSS JOIN "AspNetUsers" u;
        """;

    private static readonly string[] Tables =
    [
        "AspNetUsers", "Boards", "Memberships", "Lists", "Cards", "ChecklistItems", "Labels", "CardLabels", "Assignees",
    ];

    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task Everything_is_kept_and_those_who_were_Members_are_Editors()
    {
        var connectionString = postgres.NewDatabaseConnectionString();
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
        await db.GetService<IMigrator>().MigrateAsync(LastMigrationBefore, cancel);
        var password = new PasswordHasher<AppUser>().HashPassword(null!, TaskBoardApp.Password);
        await db.Database.ExecuteSqlRawAsync(Data, [password], cancel);
        var before = await RowsAsync(connectionString);

        await using var app = new TaskBoardApp(postgres) { ConnectionString = connectionString };
        app.CreateBrowser(); // Starts the application, which upgrades the database.

        Assert.Equal(
            before.Select(row => row.Replace("\"Role\": \"Member\"", "\"Role\": \"Editor\"")).Order(),
            (await RowsAsync(connectionString)).Order());
        var olga = await app.SignInAsync("olga@example.test");
        var tile = Assert.Single((await olga.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        var board = (await olga.GetFromJsonAsync<BoardDto>($"/api/boards/{tile.Id}", cancel))!;
        Assert.Equal(
            [("Mats", BoardRole.Editor), ("Olga", BoardRole.Owner)],
            board.Members.Select(m => (m.Name, m.Role)));
        var card = Assert.Single(board.Cards);
        Assert.Equal(("On the board", 4, 2), (card.Title, card.Version, card.AssigneeIds.Count));
        var mats = await app.SignInAsync("mats@example.test");
        await mats.AddCardAsync(tile.Id, card.ListId, "Theirs to add, as before");
    }

    /// <summary>Every row of those tables, as JSON.</summary>
    private async Task<List<string>> RowsAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancel);
        var rows = new List<string>();
        foreach (var table in Tables)
        {
            await using var command = new NpgsqlCommand($"""SELECT to_jsonb(t)::text FROM "{table}" t""", connection);
            await using var reader = await command.ExecuteReaderAsync(cancel);
            while (await reader.ReadAsync(cancel))
                rows.Add($"{table} {reader.GetString(0)}");
        }

        return rows;
    }
}
