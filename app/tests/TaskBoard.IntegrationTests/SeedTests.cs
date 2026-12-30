using System.Net.Http.Json;

using TaskBoard.Shared;

namespace TaskBoard.IntegrationTests;

public sealed class SeedTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_seeded_board_matches_the_task_description()
    {
        using var bob = await app.SignedInAsync(Api.Bob);
        var summary = Assert.Single((await bob.GetFromJsonAsync<BoardSummaryDto[]>("/api/boards", Ct))!, b => b.Name == "Website relaunch");

        var board = (await bob.GetFromJsonAsync<BoardDto>($"/api/boards/{summary.Id}", Ct))!;

        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var members = board.Members.ToDictionary(m => m.UserId, m => m.Name.Split(' ')[0]);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var rows = from list in board.Lists
                   from card in list.Cards
                   select string.Join('|',
                       list.Name,
                       card.Title,
                       string.Join(',', card.LabelIds.Select(id => labels[id])),
                       card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
                       card.Checklist.Count > 0 ? $"{card.Checklist.Count(i => i.Done)}/{card.Checklist.Count}" : "",
                       string.Join(',', card.AssigneeIds.Select(id => members[id])));

        Assert.Equal(
            [
                "Backlog|Write the redirect map|Content|||",
                "Backlog|Choose an analytics tool|Research|14||Bob",
                "Backlog|Collect customer quotes|Content,Marketing||0/4|",
                "In progress|Design the pricing page|Design|2|3/5|Alice",
                "In progress|Move the blog to the new CMS|Development,Content|-1|6/9|Alice,Bob",
                "Review|Accessibility audit|Design,Research|1|4/4|Bob",
                "Review|Contact form with spam filter|Development|||Alice",
                "Done|Set up the staging environment|Development||3/3|Bob",
            ],
            rows);
        Assert.Equal(BoardRole.Member, board.Role);
    }
}
