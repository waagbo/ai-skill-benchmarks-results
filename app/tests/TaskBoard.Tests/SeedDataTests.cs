using System.Net.Http.Json;
using TaskBoard.Shared;

namespace TaskBoard.Tests;

public sealed class SeedDataTests(Database database)
{
    [Fact]
    public async Task The_demo_board_matches_the_task_description()
    {
        var ct = TestContext.Current.CancellationToken;
        using var alice = await database.App.SignInAsync("alice");
        var summary = (await alice.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", ct))!.Single(b => b.Name == "Website relaunch");
        var board = await alice.GetBoardAsync(summary.Id);
        var today = DateOnly.FromDateTime(DateTime.Today);

        Assert.True(board.IsOwner);
        Assert.Equal([("Alice Berg", true), ("Bob Lind", false)], board.Members.Select(m => (m.DisplayName, m.IsOwner)));

        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.UserId, m => m.DisplayName.Split(' ')[0]);
        var rows = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(';',
            list.Name,
            card.Title,
            string.Join(',', card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? (due.DayNumber - today.DayNumber).ToString() : "",
            card.ChecklistTotal > 0 ? $"{card.ChecklistDone}/{card.ChecklistTotal}" : "",
            string.Join(',', card.AssigneeIds.Select(id => people[id])))));

        Assert.Equal(
        [
            "Backlog;Write the redirect map;Content;;;",
            "Backlog;Choose an analytics tool;Research;14;;Bob",
            "Backlog;Collect customer quotes;Content,Marketing;;0/4;",
            "In progress;Design the pricing page;Design;2;3/5;Alice",
            "In progress;Move the blog to the new CMS;Development,Content;-1;6/9;Alice,Bob",
            "Review;Accessibility audit;Design,Research;1;4/4;Bob",
            "Review;Contact form with spam filter;Development;;;Alice",
            "Done;Set up the staging environment;Development;;3/3;Bob",
        ], rows);

        using var carol = await database.App.SignInAsync("carol");
        Assert.DoesNotContain((await carol.GetFromJsonAsync<List<BoardSummaryDto>>("/api/boards", ct))!, b => b.Id == summary.Id);
    }
}
