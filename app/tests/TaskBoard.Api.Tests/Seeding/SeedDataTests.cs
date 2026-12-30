using TaskBoard.Api.Tests.Support;
using TaskBoard.Contracts.Boards;

namespace TaskBoard.Api.Tests.Seeding;

public sealed class SeedDataTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        var alice = await app.SignInAsync(Seed.Alice);
        var board = await alice.SeededBoardAsync();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.UserId, m => m.Name.Split(' ')[0]);

        // List | Card | Labels | Due in days | Checklist | Assigned
        var actual = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" | ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => labels[id]).Order()),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            card.Checklist.Count == 0 ? "" : $"{card.Checklist.Count(i => i.IsDone)} of {card.Checklist.Count}",
            string.Join(", ", card.AssigneeIds.Select(id => people[id]).Order()))));

        Assert.Equal(
            [
                "Backlog | Write the redirect map | Content |  |  | ",
                "Backlog | Choose an analytics tool | Research | 14 |  | Bob",
                "Backlog | Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "In progress | Design the pricing page | Design | 2 | 3 of 5 | Alice",
                "In progress | Move the blog to the new CMS | Content, Development | -1 | 6 of 9 | Alice, Bob",
                "Review | Accessibility audit | Design, Research | 1 | 4 of 4 | Bob",
                "Review | Contact form with spam filter | Development |  |  | Alice",
                "Done | Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            actual);
    }

    [Fact]
    public async Task Carol_has_no_boards()
    {
        var carol = await app.SignInAsync(Seed.Carol);

        Assert.Empty(await carol.BoardsAsync());
    }
}

public sealed class RestartTests(AppFixture app) : IClassFixture<AppFixture>
{
    [Fact]
    public async Task A_restart_keeps_the_data_and_does_not_seed_again()
    {
        var before = await app.SignInAsync(Seed.Alice);
        var created = await before.CreateBoardAsync("Kept");

        await app.RestartAsync();

        var after = await app.SignInAsync(Seed.Alice);
        Assert.Equal(["Kept", Seed.Board], (await after.BoardsAsync()).Select(b => b.Name));
        Assert.Equal(created.Id, (await after.BoardsAsync())[0].Id);
    }
}
