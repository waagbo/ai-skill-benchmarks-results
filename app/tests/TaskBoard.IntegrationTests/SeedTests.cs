using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public class SeedTests(PostgresServer postgres)
{
    [Fact]
    public async Task An_empty_database_in_development_gets_the_data_of_TASK_md()
    {
        await using var app = new TestApp(postgres, "Development");
        var today = DateOnly.FromDateTime(app.Clock.GetUtcNow().UtcDateTime);
        var alice = await app.SignedInAsync("alice@example.test");

        var summary = Assert.Single((await alice.OverviewAsync()).Boards);
        var board = await alice.BoardAsync(summary.Id);

        Assert.Equal("Website relaunch", board.Name);
        Assert.True(board.IsOwner);
        Assert.Equal(["Alice Berg (owner)", "Bob Lind"], board.Members.Select(m => m.IsOwner ? $"{m.Name} (owner)" : m.Name));
        Assert.Equal(
            ["Content Purple", "Design Orange", "Development Blue", "Marketing Pink", "Research Teal"],
            board.Labels.Select(l => $"{l.Name} {l.Color}"));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));

        var cards = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" / ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name).Order()),
            card.DueDate is { } due ? $"{due.DayNumber - today.DayNumber:+#;-#;0}" : "",
            card.Checklist.Count == 0 ? "" : $"{card.Checklist.Count(i => i.Done)} of {card.Checklist.Count}",
            string.Join(", ", card.AssigneeIds.Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0])))));
        Assert.Equal(
            [
                "Backlog / Write the redirect map / Content /  /  / ",
                "Backlog / Choose an analytics tool / Research / +14 /  / Bob",
                "Backlog / Collect customer quotes / Content, Marketing /  / 0 of 4 / ",
                "In progress / Design the pricing page / Design / +2 / 3 of 5 / Alice",
                "In progress / Move the blog to the new CMS / Content, Development / -1 / 6 of 9 / Alice, Bob",
                "Review / Accessibility audit / Design, Research / +1 / 4 of 4 / Bob",
                "Review / Contact form with spam filter / Development /  /  / Alice",
                "Done / Set up the staging environment / Development /  / 3 of 3 / Bob",
            ],
            cards);

        var pricing = board.Lists[1].Cards[0];
        Assert.Equal("Show the three plans side by side, with the yearly price first.\nThe comparison table goes below the plans.", pricing.Description);
        Assert.Equal(
            ["Compare three layouts", "Agree on the plan names", "Draw the desktop version", "Draw the tablet version", "Review with sales"],
            pricing.Checklist.Select(i => i.Text));

        var bob = await app.SignedInAsync("bob@example.test");
        Assert.Single((await bob.OverviewAsync()).Boards);
        var carol = await app.SignedInAsync("carol@example.test");
        Assert.Empty((await carol.OverviewAsync()).Boards);
    }

    [Fact]
    public async Task A_database_with_data_is_left_alone_and_what_was_changed_stays_after_a_restart()
    {
        var database = postgres.ConnectionString($"test_{Guid.NewGuid():N}");
        await using (var first = new TestApp(database, "Development"))
        {
            var alice = await first.SignedInAsync("alice@example.test");
            await alice.CreateBoardAsync("Second");
        }

        await using var restarted = new TestApp(database, "Development");
        var again = await restarted.SignedInAsync("alice@example.test");

        Assert.Equal(["Second", "Website relaunch"], (await again.OverviewAsync()).Boards.Select(b => b.Name));
    }

    [Fact]
    public async Task Outside_development_nothing_is_seeded()
    {
        await using var app = new TestApp(postgres);

        var response = await app.Browser().PostAsync("/api/auth/login", new LoginRequest("alice@example.test", TestApp.Password));

        await response.AssertRefusedAsync(System.Net.HttpStatusCode.Unauthorized, "sign_in_failed");
    }
}
