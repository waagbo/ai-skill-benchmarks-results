using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using TaskBoard.Contracts;

namespace TaskBoard.IntegrationTests;

/// <summary>Compares what the API returns with the seed data table in TASK.md.</summary>
public sealed class SeedTests(AppFixture app)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("alice@example.test", BoardRole.Owner)]
    [InlineData("bob@example.test", BoardRole.Member)]
    public async Task Alice_and_bob_see_the_seeded_board(string email, BoardRole role)
    {
        using var client = await app.SignInAsync(email);

        var board = await SeededBoardAsync(client);

        Assert.Equal(role, board.Role);
        Assert.Equal(["Alice Berg", "Bob Lind"], board.Members.Select(m => m.Name));
    }

    [Fact]
    public async Task Carol_sees_no_boards()
    {
        using var client = await app.SignInAsync("carol@example.test");

        Assert.Empty((await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct))!);
    }

    [Fact]
    public async Task A_non_member_gets_the_same_answer_as_for_a_board_that_does_not_exist()
    {
        using var alice = await app.SignInAsync("alice@example.test");
        using var carol = await app.SignInAsync("carol@example.test");
        var board = await SeededBoardAsync(alice);

        var existing = await carol.GetAsync($"/api/boards/{board.Id}", Ct);
        var missing = await carol.GetAsync($"/api/boards/{Guid.NewGuid()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, existing.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(await missing.Content.ReadAsStringAsync(Ct), await existing.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task The_seeded_lists_and_cards_match_the_table()
    {
        using var client = await app.SignInAsync("alice@example.test");
        var board = await SeededBoardAsync(client);
        var today = DateOnly.FromDateTime(DateTime.Now);
        var labels = board.Labels.ToDictionary(l => l.Id, l => l.Name);
        var people = board.Members.ToDictionary(m => m.UserId, m => m.Name.Split(' ')[0]);

        var rows = board.Lists.SelectMany(list => list.Cards.Select(card => string.Join(" | ",
            list.Name,
            card.Title,
            string.Join(", ", card.LabelIds.Select(id => labels[id])),
            card.DueDate is { } due ? $"{due.DayNumber - today.DayNumber:+0;-0;0}" : "",
            card.Checklist.Count == 0 ? "" : $"{card.Checklist.Count(i => i.Done)} of {card.Checklist.Count}",
            string.Join(", ", card.AssigneeIds.Select(id => people[id])))));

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
        ], rows);
        Assert.Equal(["Backlog", "In progress", "Review", "Done"], board.Lists.Select(l => l.Name));
        Assert.Equal(
        [
            ("Content", LabelColor.Purple), ("Design", LabelColor.Amber), ("Development", LabelColor.Blue),
            ("Marketing", LabelColor.Pink), ("Research", LabelColor.Teal),
        ], board.Labels.Select(l => (l.Name, l.Color)));
    }

    [Fact]
    public async Task The_database_holds_the_seed_once()
    {
        await using var db = await app.CreateDbContextAsync();

        Assert.Equal(1, await db.Boards.CountAsync(b => b.Name == "Website relaunch", Ct));
    }

    private static async Task<BoardDetail> SeededBoardAsync(HttpClient client)
    {
        var boards = await client.GetFromJsonAsync<List<BoardSummary>>("/api/boards", Ct);
        var summary = Assert.Single(boards!, b => b.Name == "Website relaunch");
        return (await client.GetFromJsonAsync<BoardDetail>($"/api/boards/{summary.Id}", Ct))!;
    }
}
