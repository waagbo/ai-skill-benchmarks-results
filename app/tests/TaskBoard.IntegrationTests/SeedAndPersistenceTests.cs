using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Server.Data;
using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SeedAndPersistenceTests(AppFixture fixture)
{
    [Fact]
    public async Task The_seed_data_is_the_data_of_the_task_description()
    {
        var alice = await fixture.AliceAsync();
        var boards = await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", TestContext.Current.CancellationToken);
        var seeded = Assert.Single(boards!, b => b.Name == "Website relaunch");
        var board = await new TestBoard(alice, seeded.Id).ReadAsync();
        var today = DateOnly.FromDateTime(DateTime.Now);

        Assert.Equal(["Alice Berg: Owner", "Bob Lind: Member"], board.Members.Select(m => $"{m.DisplayName}: {m.Role}"));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));

        // List | Card | Labels | Due | Checklist | Assigned
        var rows =
            from list in board.Lists
            from card in list.Cards
            let labels = string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name))
            let due = card.DueDate is { } date ? $"{date.DayNumber - today.DayNumber:+0;-0}" : ""
            let checklist = card.ChecklistTotal > 0 ? $"{card.ChecklistDone} of {card.ChecklistTotal}" : ""
            let assigned = string.Join(", ", board.Members.Where(m => card.AssigneeIds.Contains(m.UserId)).Select(m => m.DisplayName.Split(' ')[0]))
            select $"{list.Name} | {card.Title} | {labels} | {due} | {checklist} | {assigned}";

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

        var carol = await fixture.CarolAsync();
        var carols = await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", TestContext.Current.CancellationToken);
        Assert.DoesNotContain(carols!, b => b.Id == seeded.Id);
    }

    [Fact]
    public async Task Seeding_a_database_that_has_data_changes_nothing()
    {
        var before = await fixture.QueryAsync(db => db.Users.CountAsync(u => u.Email!.EndsWith("@example.test") && !u.Email.StartsWith("user-")));

        await DevelopmentSeeder.MigrateAndSeedAsync(fixture.App.Services);

        var after = await fixture.QueryAsync(db => db.Users.CountAsync(u => u.Email!.EndsWith("@example.test") && !u.Email.StartsWith("user-")));
        Assert.Equal(3, before);
        Assert.Equal(before, after);
        Assert.Equal(1, await fixture.QueryAsync(db => db.Boards.CountAsync(b => b.Name == "Website relaunch")));
    }

    [Fact]
    public async Task Changes_are_still_there_after_the_application_restarts()
    {
        var alice = await fixture.AliceAsync();
        var board = await TestBoard.CreateAsync(alice);
        await board.AddCardAsync(await board.AddListAsync("To do"), "Keep me");

        await using var restarted = fixture.CreateApp();
        var client = AppFixture.Anonymous(restarted);
        await client.PostAsJsonAsync("/api/auth/login", new LoginRequest("alice@example.test", AppFixture.Password), TestContext.Current.CancellationToken);

        Assert.Equal("To do: Keep me", await new TestBoard(client, board.Id).LayoutAsync());
    }
}
