using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Data.Entities;
using TaskBoard.Shared;

namespace TaskBoard.Data.Tests;

public class SeedTests(PostgresFixture postgres)
{
    [Fact]
    public async Task Users_of_the_specification_can_sign_in_with_the_password()
    {
        await using var db = PostgresFixture.Connect(await postgres.CreateSeededDatabaseAsync());

        var users = await db.Users.OrderBy(u => u.Email).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(
            ["alice@example.test Alice Berg", "bob@example.test Bob Lind", "carol@example.test Carol Dahl"],
            users.Select(u => $"{u.Email} {u.DisplayName}"));
        var normalizer = new UpperInvariantLookupNormalizer();
        Assert.All(users, user =>
        {
            Assert.Equal(user.Email, user.UserName);
            Assert.Equal(normalizer.NormalizeName(user.UserName), user.NormalizedUserName);
            Assert.Equal(normalizer.NormalizeEmail(user.Email), user.NormalizedEmail);
            Assert.Equal(
                PasswordVerificationResult.Success,
                new PasswordHasher<User>().VerifyHashedPassword(user, user.PasswordHash!, "Passw0rd!"));
        });
    }

    [Fact]
    public async Task Board_has_the_members_and_labels_of_the_specification()
    {
        await using var db = PostgresFixture.Connect(await postgres.CreateSeededDatabaseAsync());

        var board = await db.Boards
            .Include(b => b.Members).ThenInclude(m => m.User)
            .Include(b => b.Labels)
            .SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Website relaunch", board.Name);
        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(m => (m.User.DisplayName, m.Role)).OrderBy(m => m.DisplayName));
        Assert.Equal(
            [
                ("Content", LabelColor.Purple),
                ("Design", LabelColor.Orange),
                ("Development", LabelColor.Blue),
                ("Marketing", LabelColor.Pink),
                ("Research", LabelColor.Teal),
            ],
            board.Labels.Select(l => (l.Name, l.Color)).OrderBy(l => l.Name));
    }

    [Fact]
    public async Task Cards_match_the_table_of_the_specification()
    {
        await using var db = PostgresFixture.Connect(await postgres.CreateSeededDatabaseAsync());

        var cards = await db.Cards
            .Include(c => c.List)
            .Include(c => c.Labels).ThenInclude(cl => cl.Label)
            .Include(c => c.Assignees).ThenInclude(a => a.Member).ThenInclude(m => m.User)
            .Include(c => c.Checklist)
            .OrderBy(c => c.List.Position).ThenBy(c => c.Position)
            .ToListAsync(TestContext.Current.CancellationToken);

        // List | card | labels in order | due, in days from seeding | checklist | assigned
        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content | | |",
                "Backlog | Choose an analytics tool | Research | 14 | | Bob",
                "Backlog | Collect customer quotes | Content, Marketing | | 0 of 4 |",
                "In progress | Design the pricing page | Design | 2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | 1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development | | | Alice",
                "Done | Set up the staging environment | Development | | 3 of 3 | Bob",
            ],
            cards.Select(Describe));
    }

    [Fact]
    public async Task Seeding_a_database_with_users_changes_nothing()
    {
        var connectionString = await postgres.CreateSeededDatabaseAsync();
        await using var db = PostgresFixture.Connect(connectionString);

        await Seeding.DevelopmentSeed.SeedAsync(db, PostgresFixture.Today.AddDays(1));

        Assert.Equal(3, await db.Users.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, await db.Boards.CountAsync(TestContext.Current.CancellationToken));
        Assert.Equal(8, await db.Cards.CountAsync(TestContext.Current.CancellationToken));
    }

    private static string Describe(Card card)
    {
        string[] columns =
        [
            card.List.Name,
            card.Title,
            string.Join(", ", card.Labels.OrderBy(l => l.Position).Select(l => l.Label.Name)),
            card.DueDate is { } due ? $"{due.DayNumber - PostgresFixture.Today.DayNumber}" : "",
            card.Checklist.Count > 0 ? $"{card.Checklist.Count(i => i.IsDone)} of {card.Checklist.Count}" : "",
            string.Join(", ", card.Assignees.Select(a => a.Member.User.DisplayName.Split(' ')[0]).Order()),
        ];

        // Empty columns collapse to "| |", as in the expected rows.
        return string.Join(" |", columns.Select((column, index) => index == 0 || column == "" ? column : $" {column}"));
    }
}
