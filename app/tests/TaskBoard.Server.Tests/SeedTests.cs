using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.Server.Tests;

/// <summary>The seed data is part of what TASK.md promises, so it is checked line by line.</summary>
public class SeedTests(ServerFixture server)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        var alice = await server.SignIn("alice");
        var summary = (await TestBoard.Body<List<BoardSummaryDto>>(await alice.GetAsync("/api/boards", Ct)))
            .Single(b => b.Name == "Website relaunch");
        var board = await TestBoard.Body<BoardDto>(await alice.GetAsync($"/api/boards/{summary.Id}", Ct));
        var seededOn = await server.WithDatabase(async db =>
            DateOnly.FromDateTime((await db.Boards.SingleAsync(b => b.Id == summary.Id, Ct)).CreatedAt.ToLocalTime().Date));

        Assert.Equal(
            [("Alice Berg", BoardRole.Owner), ("Bob Lind", BoardRole.Member)],
            board.Members.Select(m => (m.Name, m.Role)));

        string Describe(CardSummaryDto card)
        {
            var labels = string.Join(", ", card.LabelIds.Select(id => board.Labels.Single(l => l.Id == id).Name));
            var due = card.DueDate is { } date ? $"{date.DayNumber - seededOn.DayNumber:+0;-0}" : "";
            var checklist = card.ChecklistTotal > 0 ? $"{card.ChecklistDone} of {card.ChecklistTotal}" : "";
            var assigned = string.Join(", ", card.AssigneeIds.Select(id => board.Members.Single(m => m.Id == id).Name.Split(' ')[0]));
            return $"{card.Title}|{labels}|{due}|{checklist}|{assigned}";
        }

        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
            [
                "Write the redirect map|Content|||",
                "Choose an analytics tool|Research|+14||Bob",
                "Collect customer quotes|Content, Marketing||0 of 4|",
                "Design the pricing page|Design|+2|3 of 5|Alice",
                "Move the blog to the new CMS|Development, Content|-1|6 of 9|Alice, Bob",
                "Accessibility audit|Design, Research|+1|4 of 4|Bob",
                "Contact form with spam filter|Development|||Alice",
                "Set up the staging environment|Development||3 of 3|Bob",
            ],
            board.Lists.SelectMany(l => l.Cards).Select(Describe));
    }

    [Fact]
    public async Task Carol_is_seeded_without_a_board_of_the_seed_data()
    {
        var carol = await server.SignIn("carol");
        var boards = await TestBoard.Body<List<BoardSummaryDto>>(await carol.GetAsync("/api/boards", Ct));

        Assert.DoesNotContain(boards, b => b.Name == "Website relaunch");
    }
}
