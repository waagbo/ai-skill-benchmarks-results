using System.Net;
using System.Net.Http.Json;
using TaskBoard.Shared.Boards;
using TaskBoard.Shared.Cards;
using static TaskBoard.Api.Tests.TestCards;

namespace TaskBoard.Api.Tests;

public class DueDateTests(TaskBoardApp app) : IClassFixture<TaskBoardApp>
{
    private static CardSummary Card(BoardDetails board, string title) =>
        board.Lists.SelectMany(l => l.Cards).Single(c => c.Title == title);

    [Fact]
    public async Task Save_sets_changes_and_clears_the_Due_date_and_the_Board_shows_it()
    {
        var client = await app.SignInAsync();
        var board = await SeededBoard(client);
        var url = $"/api/boards/{board.Id}/cards/{Card(board, "Write the redirect map").Id}";

        foreach (DateOnly? due in new DateOnly?[] { new(2027, 3, 1), new(2026, 2, 28), null })
        {
            var opened = (await client.GetFromJsonAsync<CardFields>(url))!;

            var response = await client.PutAsJsonAsync(url, opened with { DueDate = due });

            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.Equal(due, (await client.GetFromJsonAsync<CardFields>(url))!.DueDate);
            Assert.Equal(due, Card(await SeededBoard(client), "Write the redirect map").DueDate);
        }
    }

    [Fact]
    public async Task The_seed_has_Due_dates_relative_to_the_day_of_seeding()
    {
        await using var fresh = new TaskBoardApp();
        var before = DateOnly.FromDateTime(DateTime.Today);
        var board = await SeededBoard(await fresh.SignInAsync());
        var after = DateOnly.FromDateTime(DateTime.Today);

        var due = board.Lists.SelectMany(l => l.Cards)
            .Where(c => c.DueDate is not null)
            .ToDictionary(c => c.Title, c => c.DueDate!.Value);

        Assert.Equal(4, due.Count);
        var seeded = due["Choose an analytics tool"].AddDays(-14);
        Assert.InRange(seeded, before, after);
        Assert.Equal(seeded.AddDays(2), due["Design the pricing page"]);
        Assert.Equal(seeded.AddDays(-1), due["Move the blog to the new CMS"]);
        Assert.Equal(seeded.AddDays(1), due["Accessibility audit"]);
    }
}
