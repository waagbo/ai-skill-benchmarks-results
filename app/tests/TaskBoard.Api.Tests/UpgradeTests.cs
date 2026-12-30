using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TaskBoard.Api.Tests.Infrastructure;
using TaskBoard.Server.Data;
using TaskBoard.Shared.Contracts;
using TaskBoard.Shared.Rules;

namespace TaskBoard.Api.Tests;

/// <summary>A database of an earlier version, opened by the server as it is now.</summary>
public sealed class UpgradeTests(PostgresServer postgres)
{
    /// <summary>The newest migration of the version before Viewers and Comments.</summary>
    private const string LastMigrationBefore = "20261228202727_Assignees";

    private readonly CancellationToken cancel = TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_upgraded_database_keeps_everything_and_its_Members_become_Editors()
    {
        var connectionString = postgres.NewDatabaseConnectionString();
        await FillAsTheEarlierVersionWouldAsync(connectionString);

        await using var app = new TaskBoardApp(postgres) { ConnectionString = connectionString };
        var alice = await app.SignInAsync("alice@upgrade.test");
        var bob = await app.SignInAsync("bob@upgrade.test");

        var tile = Assert.Single((await alice.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", cancel))!);
        Assert.Equal((Id(1), "Old board"), (tile.Id, tile.Name));
        var board = (await bob.GetFromJsonAsync<BoardDto>($"/api/boards/{Id(1)}", cancel))!;
        Assert.Equal(BoardRole.Editor, board.Role);
        Assert.Equal(
            [("Alice Old", BoardRole.Owner), ("Bob Old", BoardRole.Editor)],
            board.Members.Select(m => (m.Name, m.Role)));
        Assert.Equal(["To do"], board.Lists.Select(l => l.Name));
        Assert.Equal([("Urgent", "Purple")], board.Labels.Select(l => (l.Name, l.Color.ToString())));

        var card = await bob.GetCardAsync(Id(1), Id(4));
        Assert.Equal(
            ("Old card", "Line one\nLine two", new DateOnly(2027, 1, 31), 3),
            (card.Title, card.Description, card.DueDate!.Value, card.Version));
        Assert.Equal([Id(6)], card.LabelIds);
        Assert.Equal([("Step", true)], card.Checklist.Select(i => (i.Text, i.Done)));
        Assert.Equal([Id(102)], card.AssigneeIds);
        Assert.Equal(["Set aside"], (await bob.GetArchivedCardsAsync(Id(1))).Select(c => c.Title));

        // The Member carries on as before, now as an Editor.
        var saved = await bob.SaveCardAsync(Id(1), Id(4), SaveCardRequest.From(card) with { Title = "New title" });
        Assert.True(saved.IsSuccessStatusCode);
    }

    [Fact]
    public async Task An_upgraded_Development_database_gets_Dave_as_a_Viewer()
    {
        var connectionString = postgres.NewDatabaseConnectionString();
        await FillAsTheEarlierVersionWouldAsync(connectionString, "alice@example.test", "Website relaunch");

        await using var app = new SeededTaskBoardApp(postgres) { ConnectionString = connectionString };
        var dave = await app.SignInAsync("dave@example.test");

        var board = (await dave.GetFromJsonAsync<BoardDto>($"/api/boards/{Id(1)}", cancel))!;
        Assert.Equal(BoardRole.Viewer, board.Role);
        Assert.Equal(
            [("Alice Old", BoardRole.Owner), ("Bob Old", BoardRole.Editor), ("Dave Holm", BoardRole.Viewer)],
            board.Members.Select(m => (m.Name, m.Role)));
        // Nothing else was seeded into it.
        Assert.Equal("Old card", Assert.Single(board.Cards).Title);
    }

    private async Task FillAsTheEarlierVersionWouldAsync(
        string connectionString, string aliceEmail = "alice@upgrade.test", string boardName = "Old board")
    {
        await using var db = new AppDbContext(
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
        await db.GetService<IMigrator>().MigrateAsync(LastMigrationBefore, cancel);

        // The Users' tables are as they were, so the model can write them.
        foreach (var (number, name, email) in new[] { (101, "Alice", aliceEmail), (102, "Bob", "bob@upgrade.test") })
        {
            var user = new AppUser
            {
                Id = Id(number), DisplayName = $"{name} Old", Email = email, UserName = email,
                NormalizedEmail = email.ToUpperInvariant(), NormalizedUserName = email.ToUpperInvariant(),
                SecurityStamp = Guid.NewGuid().ToString(),
            };
            user.PasswordHash = new PasswordHasher<AppUser>().HashPassword(user, TaskBoardApp.Password);
            db.Users.Add(user);
        }

        await db.SaveChangesAsync(cancel);

        // The rest as SQL, which says what was stored then, whatever the model becomes.
#pragma warning disable EF1002 // Only ids and a name of the test's own are put into it.
        await db.Database.ExecuteSqlRawAsync(
            $"""
             INSERT INTO "Boards" ("Id", "Name") VALUES ('{Id(1)}', '{boardName}');
             INSERT INTO "Memberships" ("BoardId", "UserId", "Role") VALUES
                 ('{Id(1)}', '{Id(101)}', 'Owner'), ('{Id(1)}', '{Id(102)}', 'Member');
             INSERT INTO "Lists" ("Id", "BoardId", "Name", "Position") VALUES ('{Id(2)}', '{Id(1)}', 'To do', 0);
             INSERT INTO "Cards" ("Id", "ListId", "Title", "Description", "DueDate", "Position", "Version", "ArchivedAt")
                 VALUES ('{Id(4)}', '{Id(2)}', 'Old card', E'Line one\nLine two', '2027-01-31', 0, 3, NULL),
                        ('{Id(5)}', '{Id(2)}', 'Set aside', '', NULL, 1, 1, now());
             INSERT INTO "Labels" ("Id", "BoardId", "Name", "NormalizedName", "Color")
                 VALUES ('{Id(6)}', '{Id(1)}', 'Urgent', 'URGENT', 'Purple');
             INSERT INTO "CardLabels" ("CardId", "LabelId", "Position") VALUES ('{Id(4)}', '{Id(6)}', 0);
             INSERT INTO "ChecklistItems" ("Id", "CardId", "Text", "Done", "Position")
                 VALUES ('{Id(7)}', '{Id(4)}', 'Step', TRUE, 0);
             INSERT INTO "Assignees" ("CardId", "UserId", "BoardId") VALUES ('{Id(4)}', '{Id(102)}', '{Id(1)}');
             """,
            cancel);
#pragma warning restore EF1002
    }

    private static Guid Id(int number) => new($"00000000-0000-0000-0000-{number:D12}");
}
