using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskBoard.Web.Data;

namespace TaskBoard.IntegrationTests;

public class SeedTests(PostgresServer postgres)
{
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 12, 28, 10, 0, 0, TimeSpan.Zero));
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_empty_development_database_gets_the_users_and_their_roles()
    {
        await using var app = new AppFactory(postgres.NewDatabase(), clock: Clock);

        var users = await app.QueryAsync(db => db.Users.OrderBy(u => u.Email).ToListAsync(Ct));
        var board = await app.QueryAsync(db => db.Boards.Include(b => b.Members).SingleAsync(Ct));

        Assert.Equal(
            ["alice@example.test Alice Berg", "bob@example.test Bob Lind", "carol@example.test Carol Dahl"],
            users.Select(u => $"{u.Email} {u.DisplayName}"));
        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(users[0].Id, board.OwnerId);
        Assert.Equal(new[] { users[0].Id, users[1].Id }.Order(), board.Members.Select(m => m.UserId).Order());
    }

    [Fact]
    public async Task The_cards_match_the_table_in_the_task()
    {
        await using var app = new AppFactory(postgres.NewDatabase(), clock: Clock);

        var rows = await app.QueryAsync(async db =>
        {
            var cards = await db.Cards
                .Include(c => c.List)
                .Include(c => c.Labels).ThenInclude(l => l.Label)
                .Include(c => c.Assignees).ThenInclude(a => a.User)
                .Include(c => c.Checklist)
                .OrderBy(c => c.List.Position).ThenBy(c => c.Position)
                .AsSplitQuery()
                .ToListAsync(Ct);
            var today = new DateOnly(2026, 12, 28);
            return cards.Select(c => string.Join(" | ",
                c.List.Name,
                c.Title,
                string.Join(", ", c.Labels.OrderBy(l => l.Position).Select(l => l.Label.Name)),
                c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0;0") : "",
                c.Checklist.Count == 0 ? "" : $"{c.Checklist.Count(i => i.IsDone)} of {c.Checklist.Count}",
                string.Join(", ", c.Assignees.OrderBy(a => a.Position).Select(a => a.User.DisplayName.Split(' ')[0])))).ToList();
        });

        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content |  |  | ",
                "Backlog | Choose an analytics tool | Research | +14 |  | Bob",
                "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "In progress | Design the pricing page | Design | +2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | +1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development |  |  | Alice",
                "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            rows);
    }

    [Fact]
    public async Task The_pricing_page_card_has_the_text_from_the_card_design()
    {
        await using var app = new AppFactory(postgres.NewDatabase(), clock: Clock);

        var card = await app.QueryAsync(db => db.Cards.Include(c => c.Checklist)
            .SingleAsync(c => c.Title == "Design the pricing page", Ct));

        Assert.Equal(
            "Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.",
            card.Description);
        Assert.Equal(
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
            card.Checklist.OrderBy(i => i.Position).Select(i => i.Text));
    }

    [Fact]
    public async Task Passwords_are_stored_as_hashes_that_accept_the_seed_password()
    {
        await using var app = new AppFactory(postgres.NewDatabase());

        await using var scope = app.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var alice = await users.FindByEmailAsync("alice@example.test");

        Assert.NotNull(alice);
        Assert.NotEqual("Passw0rd!", alice.PasswordHash);
        Assert.True(await users.CheckPasswordAsync(alice, "Passw0rd!"));
    }

    [Fact]
    public async Task Starting_again_on_the_same_database_adds_nothing()
    {
        var database = postgres.NewDatabase();
        await using (var first = new AppFactory(database))
            _ = first.Services;

        await using var second = new AppFactory(database);

        Assert.Equal(3, await second.QueryAsync(db => db.Users.CountAsync(Ct)));
        Assert.Equal(1, await second.QueryAsync(db => db.Boards.CountAsync(Ct)));
        Assert.Equal(8, await second.QueryAsync(db => db.Cards.CountAsync(Ct)));
    }

    [Fact]
    public async Task Outside_development_the_schema_is_created_but_nothing_is_seeded()
    {
        await using var app = new AppFactory(postgres.NewDatabase(), "Production");

        Assert.Equal(0, await app.QueryAsync(db => db.Users.CountAsync(Ct)));
        Assert.Equal(0, await app.QueryAsync(db => db.Boards.CountAsync(Ct)));
    }
}
