using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskBoard.Shared;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

/// <summary>A database of the version before comments and viewers, upgraded by a start of this one.</summary>
public sealed class UpgradeTests(AppFixture app)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_upgrade_keeps_everything_and_all_members_but_the_owners_become_editors()
    {
        var old = await OldDatabase.CreateAsync(app.ConnectionString);
        var board = await old.AddBoardAsync("Website relaunch", old.Alice, old.Bob);
        var card = await old.AddEverythingAsync(board, old.Bob);
        var before = await old.DumpAsync();

        await using var server = new WebServer(old.ConnectionString);
        using var alice = await server.SignedInAsync("alice@example.test");
        using var bob = await server.SignedInAsync("bob@example.test");
        var seen = await bob.GetAsync<BoardDto>($"api/boards/{board}");
        var opened = await alice.GetAsync<CardDetailDto>($"api/boards/{board}/cards/{card}");

        Assert.Equal(BoardRole.Editor, seen.Role);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Editor)],
            seen.Members.Take(2).Select(m => (m.Name, m.Role)));
        Assert.Equal(["Kept list"], seen.Lists.Select(l => l.Name));
        Assert.Equal("Kept card", opened.Title);
        Assert.Equal("Kept description", opened.Description);
        Assert.Equal(new DateOnly(2027, 2, 3), opened.Due);
        Assert.Equal(["Kept item"], opened.Checklist.Select(i => i.Text));
        Assert.Equal([old.Bob], opened.AssigneeIds);
        Assert.Single(opened.LabelIds);
        Assert.Equal(4, opened.Version);
        Assert.Empty(opened.Comments);

        // Every row that was there is still there, with the values it had.
        Assert.Subset((await old.DumpAsync()).ToHashSet(), before.ToHashSet());
    }

    [Fact]
    public async Task Dave_joins_the_oldest_board_of_that_name_that_Alice_owns_and_no_comments_are_seeded()
    {
        var old = await OldDatabase.CreateAsync(app.ConnectionString);
        var deleted = await old.AddBoardAsync("Website relaunch", old.Alice, deleted: true);
        var bobs = await old.AddBoardAsync("Website relaunch", old.Bob, old.Alice);
        var meant = await old.AddBoardAsync("Website relaunch", old.Alice);
        var newer = await old.AddBoardAsync("Website relaunch", old.Alice);

        await using var server = new WebServer(old.ConnectionString);
        using var dave = await server.SignedInAsync("dave@example.test");

        var board = Assert.Single(await dave.GetAsync<List<BoardSummaryDto>>("api/boards"));
        Assert.Equal(meant, board.Id);
        var seen = await dave.GetAsync<BoardDto>($"api/boards/{meant}");
        Assert.Equal(BoardRole.Viewer, seen.Role);
        Assert.Equal("Dave Holm", seen.Members.Single(m => m.Email == "dave@example.test").Name);
        Assert.Equal(0L, await old.ScalarAsync("""SELECT count(*) FROM "Comments" """));
        Assert.NotEqual(deleted, meant);
        Assert.NotEqual(bobs, newer);
    }

    [Fact]
    public async Task Without_such_a_board_Dave_is_added_without_one()
    {
        var old = await OldDatabase.CreateAsync(app.ConnectionString);
        await old.AddBoardAsync("Website relaunch", old.Bob, old.Alice);
        await old.AddBoardAsync("Something else", old.Alice);

        await using var server = new WebServer(old.ConnectionString);
        using var dave = await server.SignedInAsync("dave@example.test");

        Assert.Empty(await dave.GetAsync<List<BoardSummaryDto>>("api/boards"));
    }

    [Fact]
    public async Task A_later_start_changes_nothing_about_a_Dave_who_is_there()
    {
        var old = await OldDatabase.CreateAsync(app.ConnectionString);
        await old.AddBoardAsync("Website relaunch", old.Alice);
        // Someone with Dave's address in another letter case, on no board.
        await old.AddUserAsync("Dave@Example.test", "David");

        await using (var first = new WebServer(old.ConnectionString))
        {
            using var _ = first.CreateClient();
        }

        await using var again = new WebServer(old.ConnectionString);
        using var dave = await again.SignedInAsync("dave@example.test");

        Assert.Equal("David", (await dave.GetAsync<UserDto>("api/auth/me")).Name);
        Assert.Empty(await dave.GetAsync<List<BoardSummaryDto>>("api/boards"));
    }
}

/// <summary>A database with the first schema only, filled by SQL, because the model has moved on.</summary>
internal sealed class OldDatabase
{
    private static readonly string[] Tables =
    [
        "AspNetUsers", "Boards", "BoardMembers", "Lists", "Cards", "ChecklistItems", "Labels", "CardLabels",
        "CardAssignees",
    ];

    public required string ConnectionString { get; init; }
    public Guid Alice { get; private set; }
    public Guid Bob { get; private set; }

    public static async Task<OldDatabase> CreateAsync(string server)
    {
        var database = $"old_{Guid.NewGuid():N}";
        await ExecuteOnAsync(server, $"CREATE DATABASE {database}");
        var old = new OldDatabase
        {
            ConnectionString = new NpgsqlConnectionStringBuilder(server) { Database = database }.ConnectionString,
        };
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(old.ConnectionString).Options;
        await using (var db = new AppDbContext(options))
        {
            await db.Database.MigrateAsync("20261228212519_Initial", TestContext.Current.CancellationToken);
        }

        old.Alice = await old.AddUserAsync("alice@example.test", "Alice Berg");
        old.Bob = await old.AddUserAsync("bob@example.test", "Bob Lind");
        return old;
    }

    public async Task<Guid> AddUserAsync(string email, string name)
    {
        var id = Guid.CreateVersion7();
        var user = new AppUser { Id = id, DisplayName = name };
        var hash = new PasswordHasher<AppUser>().HashPassword(user, Browser.Password);
        await ExecuteAsync($"""
            INSERT INTO "AspNetUsers" ("Id", "DisplayName", "Color", "UserName", "NormalizedUserName", "Email",
                "NormalizedEmail", "EmailConfirmed", "PasswordHash", "SecurityStamp", "ConcurrencyStamp",
                "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount")
            VALUES ('{id}', '{name}', 1, '{email}', '{email.ToUpperInvariant()}', '{email}',
                '{email.ToUpperInvariant()}', true, '{hash}', '{Guid.NewGuid()}', '{Guid.NewGuid()}',
                false, false, true, 0)
            """);
        return id;
    }

    public async Task<Guid> AddBoardAsync(string name, Guid owner, Guid? member = null, bool deleted = false)
    {
        var id = Guid.CreateVersion7();
        await ExecuteAsync($"""
            INSERT INTO "Boards" ("Id", "Name", "OwnerId", "DeletedAt")
            VALUES ('{id}', '{name}', '{owner}', {(deleted ? "now()" : "NULL")});
            INSERT INTO "BoardMembers" ("BoardId", "UserId") VALUES ('{id}', '{owner}');
            """);
        if (member is { } other)
        {
            await ExecuteAsync($"""INSERT INTO "BoardMembers" ("BoardId", "UserId") VALUES ('{id}', '{other}')""");
        }

        return id;
    }

    /// <summary>A list with a card that uses every table. Returns the card.</summary>
    public async Task<Guid> AddEverythingAsync(Guid board, Guid assignee)
    {
        var (list, card, label) = (Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());
        await ExecuteAsync($"""
            INSERT INTO "Lists" ("Id", "BoardId", "Name", "Position") VALUES ('{list}', '{board}', 'Kept list', 0);
            INSERT INTO "Cards" ("Id", "BoardId", "ListId", "Title", "Description", "Due", "Position", "Version",
                "Placement")
            VALUES ('{card}', '{board}', '{list}', 'Kept card', 'Kept description', '2027-02-03', 0, 4, 2);
            INSERT INTO "ChecklistItems" ("Id", "CardId", "Text", "Done", "Position")
            VALUES ('{Guid.CreateVersion7()}', '{card}', 'Kept item', true, 0);
            INSERT INTO "Labels" ("Id", "BoardId", "Name", "NormalizedName", "Color")
            VALUES ('{label}', '{board}', 'Kept', 'KEPT', 2);
            INSERT INTO "CardLabels" ("CardId", "LabelId", "Position") VALUES ('{card}', '{label}', 0);
            INSERT INTO "CardAssignees" ("CardId", "UserId") VALUES ('{card}', '{assignee}');
            """);
        return card;
    }

    /// <summary>Every row, with the columns that the first schema has.</summary>
    public async Task<IReadOnlyList<string>> DumpAsync()
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        var rows = new List<string>();
        foreach (var table in Tables)
        {
            // A row as JSON without the columns that came later.
            await using var command = new NpgsqlCommand(
                $"""SELECT (to_jsonb(t) - 'IsViewer' - 'Revision')::text FROM "{table}" t""", connection);
            await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            while (await reader.ReadAsync(TestContext.Current.CancellationToken))
            {
                rows.Add($"{table} {reader.GetString(0)}");
            }
        }

        return rows;
    }

    public Task ExecuteAsync(string sql) => ExecuteOnAsync(ConnectionString, sql);

    public async Task<object?> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }

    private static async Task ExecuteOnAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
