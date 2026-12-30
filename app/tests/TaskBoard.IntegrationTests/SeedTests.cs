using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

/// <summary>The seed data of TASK.md. The other tests work on boards of their own, so this one stays as seeded.</summary>
public sealed class SeedTests(AppFixture app)
{
    [Theory]
    [InlineData("alice@example.test", true)]
    [InlineData("bob@example.test", true)]
    [InlineData("carol@example.test", false)]
    public async Task Alice_and_Bob_are_on_the_seeded_board_and_Carol_is_not(string email, bool onBoard)
    {
        using var browser = await app.Server.SignedInAsync(email);

        var boards = await browser.GetAsync<List<BoardSummaryDto>>("api/boards");

        Assert.Equal(onBoard, boards.Any(b => b.Name == "Website relaunch"));
    }

    [Fact]
    public async Task The_seeded_board_holds_the_cards_of_TASK_md()
    {
        using var browser = await app.Server.SignedInAsync("bob@example.test");
        var summary = (await browser.GetAsync<List<BoardSummaryDto>>("api/boards"))
            .Single(b => b.Name == "Website relaunch");

        var board = await browser.GetAsync<BoardDto>($"api/boards/{summary.Id}");

        var today = DateOnly.FromDateTime(DateTime.Today);
        string Describe(CardDto card) => string.Join(" | ",
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name)),
            card.Due is { } due ? (due.DayNumber - today.DayNumber).ToString("+0;-0") : "",
            card.ChecklistTotal > 0 ? $"{card.ChecklistDone} of {card.ChecklistTotal}" : "",
            string.Join(", ", card.AssigneeIds
                .Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0]).Order()));

        Assert.False(board.IsOwner);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
        Assert.Equal([true, false], board.Members.Select(m => m.IsOwner));
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
            [
                "Write the redirect map | Content |  |  | ",
                "Choose an analytics tool | Research | +14 |  | Bob",
                "Collect customer quotes | Content, Marketing |  | 0 of 4 | ",
                "Design the pricing page | Design | +2 | 3 of 5 | Alice",
                "Move the blog to the new CMS | Development, Content | -1 | 6 of 9 | Alice, Bob",
                "Accessibility audit | Design, Research | +1 | 4 of 4 | Bob",
                "Contact form with spam filter | Development |  |  | Alice",
                "Set up the staging environment | Development |  | 3 of 3 | Bob",
            ],
            board.Lists.SelectMany(l => l.Cards).Select(Describe));
        Assert.Equal(
            [
                ("Content", LabelColor.Purple),
                ("Design", LabelColor.Amber),
                ("Development", LabelColor.Blue),
                ("Marketing", LabelColor.Pink),
                ("Research", LabelColor.Teal),
            ],
            board.Labels.Select(l => (l.Name, l.Color)));
    }
}
