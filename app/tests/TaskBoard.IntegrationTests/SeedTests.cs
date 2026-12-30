using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public sealed class SeedTests(PostgresServer postgres)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_empty_development_database_gets_exactly_the_seed_data()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
        var today = DateOnly.FromDateTime(DateTime.Now);

        var users = await db.Users.OrderBy(u => u.Email).Select(u => $"{u.Email} {u.DisplayName}").ToListAsync(Ct);
        Assert.Equal(["alice@example.test Alice Berg", "bob@example.test Bob Lind", "carol@example.test Carol Dahl", "dave@example.test Dave Holm"], users);

        var board = await db.Boards
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Labels).ThenInclude(l => l.Label)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Assignees).ThenInclude(a => a.User)
            .Include(b => b.Lists).ThenInclude(l => l.Cards).ThenInclude(c => c.Checklist)
            .AsSplitQuery()
            .SingleAsync(Ct);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(["Alice Berg:Owner", "Bob Lind:Editor", "Dave Holm:Viewer"],
            board.Members.Select(m => $"{m.User.DisplayName}:{m.Role}").Order());
        Assert.Equal(["Content:Purple", "Design:Amber", "Development:Blue", "Marketing:Pink", "Research:Teal"],
            board.Labels.Select(l => $"{l.Name}:{l.Color}").Order());

        var rows = board.Lists.OrderBy(l => l.Position).SelectMany(l => l.Cards.OrderBy(c => c.Position).Select(c => string.Join(" | ",
            l.Name,
            c.Title,
            string.Join(", ", c.Labels.OrderBy(x => x.Position).Select(x => x.Label.Name)),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.Checklist.Count > 0 ? $"{c.Checklist.Count(i => i.Done)} of {c.Checklist.Count}" : "",
            string.Join(", ", c.Assignees.OrderBy(x => x.Position).Select(x => x.User.DisplayName.Split(' ')[0])))));

        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content |  |  | ",
                "Backlog | Choose an analytics tool | Research | 14 |  | Bob",
                "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "In progress | Design the pricing page | Design | 2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | 1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development |  |  | Alice",
                "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            rows);

        var pricing = board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == "Design the pricing page");
        Assert.Equal("Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.", pricing.Description);
        Assert.Equal(
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
            pricing.Checklist.OrderBy(i => i.Position).Select(i => i.Text));

        var comments = await db.Comments.OrderBy(c => c.CreatedAt).Select(c => new { c.CardId, c.Author.DisplayName, c.Text }).ToListAsync(Ct);
        Assert.All(comments, c => Assert.Equal(pricing.Id, c.CardId));
        Assert.Equal(
            ["Bob Lind: The yearly price is missing in the third plan.", "Alice Berg: Added. Can you check the wording?"],
            comments.Select(c => $"{c.DisplayName}: {c.Text}"));
    }

    [Fact]
    public async Task Restarting_does_not_seed_again_and_keeps_changes()
    {
        var connectionString = await postgres.CreateDatabaseAsync();
        await using (var first = new BoardApp(connectionString))
        {
            await using var scope = first.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();
            (await db.Boards.SingleAsync(Ct)).Name = "Renamed";
            await db.SaveChangesAsync(Ct);
        }

        await using var second = new BoardApp(connectionString);
        await using var after = second.Services.CreateAsyncScope();
        var context = after.ServiceProvider.GetRequiredService<BoardDbContext>();

        Assert.Equal("Renamed", (await context.Boards.SingleAsync(Ct)).Name);
        Assert.Equal(4, await context.Users.CountAsync(Ct));
        Assert.Equal(8, await context.Cards.CountAsync(Ct));
    }

    [Fact]
    public async Task Other_environments_get_the_schema_but_no_seed_data()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync(), "Production");
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BoardDbContext>();

        Assert.Equal(0, await db.Users.CountAsync(Ct));
        Assert.Equal(0, await db.Boards.CountAsync(Ct));
    }

    [Fact]
    public async Task Passwords_are_hashed_with_pbkdf2_sha512_and_210000_iterations()
    {
        await using var app = new BoardApp(await postgres.CreateDatabaseAsync());
        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var alice = await users.FindByEmailAsync("alice@example.test");

        var hash = Convert.FromBase64String(alice!.PasswordHash!);

        // Identity v3 layout: marker, PRF, iteration count (both big-endian).
        Assert.Equal(1, hash[0]);
        Assert.Equal(2u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(1))); // HMACSHA512
        Assert.Equal(210_000u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(hash.AsSpan(5)));
        Assert.True(await users.CheckPasswordAsync(alice, "Passw0rd!"));
    }
}
