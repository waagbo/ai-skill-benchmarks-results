using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

[Collection("app")]
public class SeedTests(AppFixture app)
{
    private async Task<BoardDto> Relaunch(HttpClient client)
    {
        var summary = Assert.Single(await client.Get<List<BoardSummaryDto>>("api/boards"), b => b.Name == "Website relaunch");
        return await client.Board(summary.Id);
    }

    [Fact]
    public async Task The_seeded_board_matches_the_task()
    {
        var alice = await app.SignIn("alice");
        var board = await Relaunch(alice);
        var today = DateOnly.FromDateTime(DateTime.Now);
        string Describe(CardDto c) => string.Join(" | ",
            c.Title,
            string.Join(", ", c.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name).Order()),
            c.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            c.Checklist.Count == 0 ? "" : $"{c.Checklist.Count(i => i.Done)} of {c.Checklist.Count}",
            string.Join(", ", c.AssigneeIds.Select(id => board.Members.Single(m => m.UserId == id).Name).Order()));

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
            [
                "Write the redirect map | Content |  |  | ",
                "Choose an analytics tool | Research | 14 |  | Bob Lind",
                "Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "Design the pricing page | Design | 2 | 3 of 5 | Alice Berg",
                "Move the blog to the new CMS | Content, Development | -1 | 6 of 9 | Alice Berg, Bob Lind",
                "Accessibility audit | Design, Research | 1 | 4 of 4 | Bob Lind",
                "Contact form with spam filter | Development |  |  | Alice Berg",
                "Set up the staging environment | Development |  | 3 of 3 | Bob Lind",
            ],
            board.Lists.SelectMany(l => l.Cards).Select(Describe));
        Assert.Equal(BoardRole.Owner, board.MyRole);
    }

    [Fact]
    public async Task Starting_again_does_not_seed_twice()
    {
        await using var second = AppFixture.Start(app.Database.GetConnectionString());
        second.CreateClient();
        var alice = await app.SignIn("alice");
        Assert.Single(await alice.Get<List<BoardSummaryDto>>("api/boards"), b => b.Name == "Website relaunch");
    }
}
